using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 死亡回放控制器（Death Replay）：纯代码实现，不依赖任何 Prefab。
///
/// 职责分三段：
///   1) 环形记录：每帧把全场方块（位置 / 尺寸 / 类型）与炮台瞄准方向写入固定容量的环形缓冲，
///      只保留最近 recordSeconds 秒；同时以更小容量记录最近若干次开火（炮口位置 + 方向）。
///   2) 判负接管：金块（CORE）漏过 0 平面触发 LivesManager 判负时，本类保存漏过瞬间的金块数据并算好诊断，
///      在引擎清场（ClearAllBlocks）之后用半透明鬼影按时间轴重演最后数秒，同时用导演机位框住整条轨迹。
///   3) 诊断输出：给出金块出现时刻、生成位置、运动轴与速度、漏过前 1 秒距离、是否曾被瞄准（含最近偏离角）、
///      视线途中被哪些方块遮挡，以及一句结论。
///
/// 触发方式：
///   - 自动：正常游玩到金块（CORE，金色）漏过 0 平面，判负瞬间自动进入回放；
///   - 手动：任意时刻按 F9，回看最近 recordSeconds 秒（临时冻结游戏，关闭后恢复）。
/// 回放中的按键：空格 = 暂停/继续，R = 重播，F9 = 关闭回放。
/// </summary>
[DefaultExecutionOrder(-40)]
public class DeathReplayController : MonoBehaviour
{
    public static DeathReplayController Instance { get; private set; }

    // ==================== 可调参数 ====================

    [Header("环形记录")]
    [Tooltip("环形缓冲保留最近多少秒的游戏时间")]
    public float recordSeconds = 6f;
    [Tooltip("每帧最多记录的方块数量（超出部分忽略，正常局面远低于该值）")]
    public int maxBlocksPerFrame = 64;
    [Tooltip("环形缓冲的帧容量（720 帧可在 120Hz 下覆盖约 6 秒）")]
    public int maxFrames = 720;
    [Tooltip("记录最近多少次开火")]
    public int maxShots = 160;

    [Header("回放")]
    [Tooltip("默认回放时长（秒）；金块存活时间更短时按实际存活时长")]
    public float defaultReplaySeconds = 6f;
    [Tooltip("回放时长上限：金块存活更久时只回放最后这么多秒")]
    public float maxReplaySeconds = 14f;
    [Tooltip("回放速度倍率")]
    public float replaySpeed = 1f;
    [Tooltip("普通鬼影透明度")]
    public float ghostAlpha = 0.22f;
    [Tooltip("金块鬼影透明度")]
    public float coreGhostAlpha = 0.60f;
    [Tooltip("回放结束后停留多久自动切到 Game Over 面板（秒，真实时间）")]
    public float autoCloseDelay = 1.2f;
    [Tooltip("是否启用导演机位（自动框住整条轨迹）")]
    public bool useDirectorCamera = true;

    [Header("按键")]
    public KeyCode manualReplayKey = KeyCode.F9;
    public bool enableManualReplay = true;

    // ==================== 采样数据结构 ====================

    /// <summary>单帧内单个方块的采样。</summary>
    public struct BlockSample
    {
        public int Id;
        public FlyingBlock.BlockType Type;
        public Vector3 Center;
        public Vector3 Half;
    }

    /// <summary>一帧的完整采样。</summary>
    private class FrameData
    {
        public float Time;
        public int Count;
        public BlockSample[] Samples;
        public bool HasAim;
        public Vector3 AimDir;
        public Vector3 Muzzle;
    }

    /// <summary>一次开火的记录。</summary>
    private struct ShotRecord
    {
        public float Time;
        public Vector3 Origin;
        public Vector3 Dir;
    }

    /// <summary>某个方块在回放区间内的时间序列关键帧。</summary>
    private struct TrackKey
    {
        public float Time;
        public Vector3 Center;
        public Vector3 Half;
    }

    /// <summary>回放用的方块轨迹（一个 id 一条）。</summary>
    private class GhostTrack
    {
        public int Id;
        public FlyingBlock.BlockType Type;
        public bool IsCore;
        public List<TrackKey> Keys = new List<TrackKey>();
        public GameObject Go;
        public MeshRenderer Renderer;
        public Material Material;
        public int Cursor;
    }

    // ==================== 运行时状态 ====================

    private FrameData[] ring;
    private int ringCursor;
    private float recordClock;
    private readonly Dictionary<int, FlyingBlock.BlockType> idType = new Dictionary<int, FlyingBlock.BlockType>();
    private readonly List<ShotRecord> shots = new List<ShotRecord>();

    private CodeTower cachedTower;
    private FlyingBlockSpawner cachedSpawner;

    // 漏过瞬间捕获的数据
    private bool hasMissData;
    private int coreId = -1;
    private FlyingBlock.BlockType coreType = FlyingBlock.BlockType.Attack;
    private float coreSpawnClock;
    private Vector3 coreSpawnPosition;
    private Vector3 coreMissPosition;
    private Vector3 coreHalf;
    private Vector3 coreMoveDir;
    private float coreSpeed;
    private float coreLifeSeconds;
    private float distanceOneSecondBefore = -1f;
    private int aimPointFrames;
    private int aimNearFrames;
    private float bestAimAngle = 180f;
    private float lastAimAgo = -1f;
    private string blockerSummary = "";
    private string diagnosisText = "";
    private bool pendingReplay;
    /// <summary>判负已发生且结算面板尚未被重开/回主页接管（用于支持再次按 F9 重看回放）。</summary>
    private bool gameOverHold;

    // 回放状态
    private bool replayActive;
    private bool replayPaused;
    private bool replayFinished;
    private bool manualReplay;
    private float replayTime;
    private float replayDuration;
    private float replayStartClock;
    private float finishedRealTime = -1f;
    private float timeScaleBeforeReplay = 1f;

    private readonly List<GhostTrack> tracks = new List<GhostTrack>();
    private readonly List<Material> ownedMaterials = new List<Material>();
    private readonly List<GameObject> ownedObjects = new List<GameObject>();

    // 相机
    private bool cameraSaved;
    private Vector3 savedCamPos;
    private Quaternion savedCamRot;
    private float savedCamFov;

    // UI
    private GameObject uiRoot;
    private Text diagText;
    private Text timeText;
    private Text stateText;
    private Image progressFill;
    private Text titleText;
    private Font uiFont;

    // ==================== 生命周期 ====================

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        ring = new FrameData[Mathf.Max(16, maxFrames)];
        for (int i = 0; i < ring.Length; i++)
        {
            ring[i] = new FrameData
            {
                Time = -9999f,
                Count = 0,
                Samples = new BlockSample[Mathf.Max(8, maxBlocksPerFrame)],
                HasAim = false
            };
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
        CleanupReplayVisuals();
    }

    private void LateUpdate()
    {
        if (replayActive)
            return;

        // 时间冻结（暂停 / 判负 / 编辑器打开）期间不采样，保证时间轴连续无空洞
        if (Time.timeScale <= 0f)
            return;

        recordClock += Time.deltaTime;
        CaptureFrame(recordClock);
    }

    private void Update()
    {
        if (enableManualReplay && Input.GetKeyDown(manualReplayKey))
        {
            if (replayActive)
            {
                CloseReplay(!manualReplay);
            }
            else if (Time.timeScale > 0f)
            {
                BeginReplay(true);
            }
            else if (gameOverHold)
            {
                // 判负结算面板显示中：允许再按一次 F9 重看这次漏过的回放
                BeginReplay(false);
            }
            return;
        }

        if (!replayActive)
            return;

        if (replayFinished)
        {
            if (autoCloseDelay >= 0f && finishedRealTime > 0f && Time.unscaledTime - finishedRealTime >= autoCloseDelay)
                CloseReplay(!manualReplay);
            return;
        }

        if (Input.GetKeyDown(KeyCode.Space))
            replayPaused = !replayPaused;

        if (Input.GetKeyDown(KeyCode.R))
            RestartReplay();

        float dt = Time.unscaledDeltaTime * Mathf.Max(0.05f, replaySpeed);
        if (!replayPaused)
            replayTime += dt;

        if (replayTime >= replayDuration)
        {
            replayTime = replayDuration;
            EvaluateReplay();
            MarkReplayFinished();
            return;
        }

        EvaluateReplay();
    }

    // ==================== 采样 ====================

    private FlyingBlockSpawner GetSpawner()
    {
        if (cachedSpawner == null)
            cachedSpawner = FlyingBlockSpawner.Instance != null ? FlyingBlockSpawner.Instance : FindObjectOfType<FlyingBlockSpawner>();
        return cachedSpawner;
    }

    private CodeTower GetTower()
    {
        if (cachedTower == null)
            cachedTower = FindObjectOfType<CodeTower>();
        return cachedTower;
    }

    /// <summary>把当前一帧的全场状态写入环形缓冲。</summary>
    private void CaptureFrame(float clock)
    {
        if (ring == null || ring.Length == 0)
            return;

        FrameData f = ring[ringCursor];
        ringCursor = (ringCursor + 1) % ring.Length;

        f.Time = clock;
        f.Count = 0;

        FlyingBlockSpawner spawner = GetSpawner();
        if (spawner != null && spawner.ActiveBlocks != null)
        {
            List<FlyingBlock> list = spawner.ActiveBlocks;
            int cap = f.Samples.Length;
            for (int i = 0; i < list.Count && f.Count < cap; i++)
            {
                FlyingBlock b = list[i];
                if (b == null || b.Destroyed)
                    continue;

                BlockSample s;
                s.Id = b.BlockId;
                s.Type = b.Type;
                s.Center = b.GeometryCenter;
                s.Half = b.HalfExtents;
                f.Samples[f.Count] = s;
                f.Count++;

                idType[s.Id] = s.Type;
            }
        }

        CodeTower tower = GetTower();
        if (tower != null)
        {
            f.HasAim = true;
            f.AimDir = tower.AimDirection;
            f.Muzzle = tower.MuzzlePosition;
        }
        else
        {
            f.HasAim = false;
        }
    }

    /// <summary>开火记录（由 CodeTower.FireLaser 调用）。</summary>
    public static void NotifyLaserShot(Vector3 origin, Vector3 dir)
    {
        DeathReplayController inst = Instance;
        if (inst == null)
            return;
        inst.RecordShot(origin, dir);
    }

    private void RecordShot(Vector3 origin, Vector3 dir)
    {
        ShotRecord s;
        s.Time = recordClock;
        s.Origin = origin;
        s.Dir = dir;
        shots.Add(s);
        if (shots.Count > Mathf.Max(8, maxShots))
            shots.RemoveAt(0);
    }

    // ==================== 判负钩子 ====================

    /// <summary>
    /// 金块漏过 0 平面（由 FlyingBlock 在调用 LivesManager.NotifyCriticalBlockMissed 之前调用）。
    /// 此处只做数据捕获与诊断计算，改用缓冲快照，不持有方块引用。
    /// </summary>
    public static void NotifyCoreMissed(FlyingBlock core)
    {
        DeathReplayController inst = Instance;
        if (inst == null || core == null)
            return;
        inst.CaptureMiss(core);
    }

    private void CaptureMiss(FlyingBlock core)
    {
        hasMissData = true;

        coreId = core.BlockId;
        coreType = core.Type;
        coreSpawnClock = ComputeCoreSpawnClock(coreId, core);
        coreSpawnPosition = ComputeCoreSpawnPosition(coreId, core);
        coreMissPosition = core.GeometryCenter;
        coreHalf = core.HalfExtents;
        coreMoveDir = core.Velocity.sqrMagnitude > 0.0001f ? core.Velocity.normalized : Vector3.forward;
        coreSpeed = core.Velocity.magnitude;
        coreLifeSeconds = Mathf.Max(0f, recordClock - coreSpawnClock);

        // 最终状态补一帧，保证回放末尾就是漏过瞬间
        CaptureFrame(recordClock);

        if (idType.ContainsKey(coreId) == false)
            idType[coreId] = coreType;

        ComputeAimStats();
        ComputeDistanceOneSecondBefore();
        ComputeBlockers();

        diagnosisText = BuildDiagnosisText();
        pendingReplay = true;
    }

    private float ComputeCoreSpawnClock(int id, FlyingBlock core)
    {
        float t = Mathf.Max(0f, recordClock - core.AliveSeconds);
        // 优先用缓冲里该 id 出现的第一帧时间（更精确）
        float earliest = float.MaxValue;
        for (int i = 0; i < ring.Length; i++)
        {
            FrameData f = ring[i];
            if (f == null || f.Count <= 0)
                continue;
            for (int k = 0; k < f.Count; k++)
            {
                if (f.Samples[k].Id == id && f.Time < earliest)
                    earliest = f.Time;
            }
        }
        return earliest < float.MaxValue ? earliest : t;
    }

    private Vector3 ComputeCoreSpawnPosition(int id, FlyingBlock core)
    {
        FrameData best = null;
        for (int i = 0; i < ring.Length; i++)
        {
            FrameData f = ring[i];
            if (f == null || f.Count <= 0)
                continue;
            for (int k = 0; k < f.Count; k++)
            {
                if (f.Samples[k].Id != id)
                    continue;
                if (best == null || f.Time < best.Time)
                    best = f;
            }
        }

        if (best != null)
        {
            for (int k = 0; k < best.Count; k++)
            {
                if (best.Samples[k].Id == id)
                    return best.Samples[k].Center;
            }
        }
        return core.GeometryCenter;
    }

    /// <summary>统计：炮台在它存活期间是否曾把瞄准线指向它（含擦边）。</summary>
    private void ComputeAimStats()
    {
        aimPointFrames = 0;
        aimNearFrames = 0;
        bestAimAngle = 180f;
        lastAimAgo = -1f;

        for (int i = 0; i < ring.Length; i++)
        {
            FrameData f = ring[i];
            if (f == null || f.Count <= 0 || !f.HasAim)
                continue;
            if (f.Time < coreSpawnClock - 0.001f)
                continue;

            BlockSample coreSample;
            if (!TryFindSample(f, coreId, out coreSample))
                continue;

            Vector3 toCore = coreSample.Center - f.Muzzle;
            float dist = toCore.magnitude;
            if (dist < 0.01f || dist > 60f)
                continue;

            float angle = Vector3.Angle(f.AimDir, toCore);
            float angularRadius = Mathf.Atan2(coreSample.Half.magnitude, dist) * Mathf.Rad2Deg;

            if (angle <= angularRadius)
            {
                aimPointFrames++;
                RecordAimAngle(f.Time, angle);
            }
            else if (angle <= angularRadius + 5f)
            {
                aimNearFrames++;
                RecordAimAngle(f.Time, angle);
            }
        }
    }

    private void RecordAimAngle(float frameTime, float angle)
    {
        if (angle < bestAimAngle)
            bestAimAngle = angle;
        float ago = Mathf.Max(0f, recordClock - frameTime);
        if (lastAimAgo < 0f || ago < lastAimAgo)
            lastAimAgo = ago;
    }

    /// <summary>漏过前 1 秒时，金块到 0 平面（最近一条边）的距离。</summary>
    private void ComputeDistanceOneSecondBefore()
    {
        distanceOneSecondBefore = -1f;
        float target = recordClock - 1f;
        FrameData best = null;

        for (int i = 0; i < ring.Length; i++)
        {
            FrameData f = ring[i];
            if (f == null || f.Count <= 0 || f.Time > target)
                continue;
            if (!HasSample(f, coreId))
                continue;
            if (best == null || f.Time > best.Time)
                best = f;
        }

        if (best == null)
            return;

        BlockSample s;
        if (TryFindSample(best, coreId, out s))
            distanceOneSecondBefore = DistanceToZeroPlane(s.Center, s.Half);
    }

    /// <summary>漏过那一刻，视线方向上位于金块之前（更近）的方块。</summary>
    private void ComputeBlockers()
    {
        blockerSummary = "";

        // 找最后一次指向它的帧
        FrameData aimFrame = null;
        float bestAngle = 180f;
        for (int i = 0; i < ring.Length; i++)
        {
            FrameData f = ring[i];
            if (f == null || f.Count <= 0 || !f.HasAim)
                continue;
            if (f.Time < coreSpawnClock - 0.001f)
                continue;

            BlockSample coreSample;
            if (!TryFindSample(f, coreId, out coreSample))
                continue;

            Vector3 toCore = coreSample.Center - f.Muzzle;
            float dist = toCore.magnitude;
            if (dist < 0.01f)
                continue;
            float angle = Vector3.Angle(f.AimDir, toCore);
            if (angle < bestAngle)
            {
                bestAngle = angle;
                aimFrame = f;
            }
        }

        if (aimFrame == null)
            return;

        BlockSample coreNow;
        if (!TryFindSample(aimFrame, coreId, out coreNow))
            return;

        Vector3 origin = aimFrame.Muzzle;
        Vector3 dir = aimFrame.AimDir;
        Vector3 toCoreV = coreNow.Center - origin;
        float coreDist = Vector3.Project(toCoreV, dir).magnitude;

        List<string> parts = new List<string>();
        List<float> dists = new List<float>();

        for (int i = 0; i < aimFrame.Count; i++)
        {
            BlockSample s = aimFrame.Samples[i];
            if (s.Id == coreId)
                continue;

            Vector3 rel = s.Center - origin;
            float t = Vector3.Dot(rel, dir);
            if (t <= 0.05f || t >= coreDist)
                continue;

            Vector3 closest = origin + dir * t;
            float perp = Vector3.Distance(closest, s.Center);
            float radius = s.Half.magnitude;
            if (perp > radius)
                continue;

            parts.Add(Localization.IsChinese ? BlockTypeCatalog.GetNameZh(s.Type) : BlockTypeCatalog.GetNameEn(s.Type));
            dists.Add(t);
        }

        if (parts.Count == 0)
            return;

        // 按距离升序挑最近 3 个
        for (int i = 0; i < parts.Count; i++)
        {
            for (int j = i + 1; j < parts.Count; j++)
            {
                if (dists[j] < dists[i])
                {
                    float td = dists[i]; dists[i] = dists[j]; dists[j] = td;
                    string ts = parts[i]; parts[i] = parts[j]; parts[j] = ts;
                }
            }
        }

        int show = Mathf.Min(3, parts.Count);
        string joined = "";
        for (int i = 0; i < show; i++)
        {
            if (i > 0)
                joined += " / ";
            joined += Localization.IsChinese
                ? parts[i] + "(距离 " + dists[i].ToString("F1") + ")"
                : parts[i] + " (dist " + dists[i].ToString("F1") + ")";
        }
        if (parts.Count > show)
            joined += Localization.IsChinese ? " 等 " + parts.Count + " 个" : " +" + (parts.Count - show) + " more";

        blockerSummary = joined;
    }

    private static bool HasSample(FrameData f, int id)
    {
        for (int i = 0; i < f.Count; i++)
        {
            if (f.Samples[i].Id == id)
                return true;
        }
        return false;
    }

    private static bool TryFindSample(FrameData f, int id, out BlockSample sample)
    {
        for (int i = 0; i < f.Count; i++)
        {
            if (f.Samples[i].Id == id)
            {
                sample = f.Samples[i];
                return true;
            }
        }
        sample = default(BlockSample);
        return false;
    }

    /// <summary>方块最近一条边到 0 平面的距离（已穿过则返回负值）。</summary>
    private static float DistanceToZeroPlane(Vector3 center, Vector3 half)
    {
        float dx = center.x - half.x;
        float dy = center.y - half.y;
        float dz = center.z - half.z;
        float min = Mathf.Min(dx, Mathf.Min(dy, dz));
        return min;
    }

    /// <summary>方块将先从哪条轴穿过 0 平面。</summary>
    private static string AxisOfTravel(Vector3 moveDir)
    {
        float ax = Mathf.Abs(moveDir.x);
        float ay = Mathf.Abs(moveDir.y);
        float az = Mathf.Abs(moveDir.z);
        if (ax >= ay && ax >= az)
            return moveDir.x >= 0f ? "+X" : "-X";
        if (ay >= az)
            return moveDir.y >= 0f ? "+Y" : "-Y";
        return moveDir.z >= 0f ? "+Z" : "-Z";
    }

    // ==================== 判负后启动回放 ====================

    /// <summary>LivesManager 清场完成后调用：若刚刚捕获到金块漏过，则立刻进入回放态。</summary>
    public static void NotifyGameOverCleared()
    {
        DeathReplayController inst = Instance;
        if (inst == null)
            return;
        inst.TryStartAfterGameOver();
    }

    private void TryStartAfterGameOver()
    {
        if (!pendingReplay)
            return;
        pendingReplay = false;
        gameOverHold = true;
        BeginReplay(false);
    }

    private void BeginReplay(bool manual)
    {
        if (replayActive)
            return;

        float end = recordClock;
        float start = end - Mathf.Clamp(maxReplaySeconds, 1f, 60f);
        if (hasMissData)
        {
            // 让回放覆盖金块从出现到漏过（过长时只取后段）
            float fromSpawn = coreSpawnClock;
            if (end - fromSpawn <= maxReplaySeconds)
                start = Mathf.Min(start, fromSpawn);
        }

        List<FrameData> frames = CollectFrames(start, end);
        if (frames.Count < 2)
        {
            // 缓冲不足（极少见）：直接放行，避免卡在回放态
            if (!manual)
                ShowGameOverPanel(true);
            return;
        }

        replayActive = true;
        replayPaused = false;
        replayFinished = false;
        manualReplay = manual;
        timeScaleBeforeReplay = Time.timeScale;
        replayStartClock = frames[0].Time;
        replayDuration = Mathf.Max(0.1f, frames[frames.Count - 1].Time - replayStartClock);
        replayTime = 0f;
        finishedRealTime = -1f;

        if (manual)
            Time.timeScale = 0f;

        HideLiveBlocks();
        BuildTracks(frames);
        BuildGhosts();
        BuildOverlays(frames);
        BuildUI();
        if (useDirectorCamera)
            ApplyDirectorCamera(frames);
        ShowGameOverPanel(false);

        EvaluateReplay();
        UpdateUiState();
    }

    private List<FrameData> CollectFrames(float start, float end)
    {
        List<FrameData> list = new List<FrameData>();
        for (int i = 0; i < ring.Length; i++)
        {
            FrameData f = ring[i];
            if (f == null || f.Count <= 0 || f.Time < -1000f)
                continue;
            if (f.Time < start - 0.001f || f.Time > end + 0.001f)
                continue;
            list.Add(f);
        }
        list.Sort(delegate (FrameData a, FrameData b) { return a.Time.CompareTo(b.Time); });
        return list;
    }

    private void BuildTracks(List<FrameData> frames)
    {
        tracks.Clear();
        Dictionary<int, GhostTrack> map = new Dictionary<int, GhostTrack>();

        for (int i = 0; i < frames.Count; i++)
        {
            FrameData f = frames[i];
            for (int k = 0; k < f.Count; k++)
            {
                BlockSample s = f.Samples[k];
                GhostTrack track;
                if (!map.TryGetValue(s.Id, out track))
                {
                    track = new GhostTrack();
                    track.Id = s.Id;
                    track.Type = s.Type;
                    track.IsCore = BlockTypeCatalog.IsCore(s.Type) || s.Id == coreId;
                    map[s.Id] = track;
                    tracks.Add(track);
                }

                TrackKey key;
                key.Time = f.Time - replayStartClock;
                key.Center = s.Center;
                key.Half = s.Half;
                track.Keys.Add(key);
            }
        }

        for (int i = 0; i < tracks.Count; i++)
            tracks[i].Cursor = 0;
    }

    // ==================== 鬼影可视化 ====================

    private void BuildGhosts()
    {
        Transform parent = GetVisualRoot().transform;

        for (int i = 0; i < tracks.Count; i++)
        {
            GhostTrack track = tracks[i];
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "ReplayGhost_" + track.Id + "_" + track.Type;
            go.transform.SetParent(parent, false);

            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                col.enabled = false;
                Destroy(col);
            }

            Color color = BlockTypeCatalog.GetColor(track.Type);
            float alpha = track.IsCore ? coreGhostAlpha : ghostAlpha;
            color.a = alpha;

            Material mat = CreateGhostMaterial(color, track.IsCore ? 1 : 0);
            track.Material = mat;
            track.Go = go;
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            track.Renderer = mr;

            go.SetActive(false);
            ownedObjects.Add(go);
        }
    }

    private void BuildOverlays(List<FrameData> frames)
    {
        Transform parent = GetVisualRoot().transform;

        GhostTrack coreTrack = null;
        if (coreId >= 0)
        {
            for (int i = 0; i < tracks.Count; i++)
            {
                if (tracks[i].Id == coreId)
                {
                    coreTrack = tracks[i];
                    break;
                }
            }
        }

        // 1) 金块飞行路径（世界坐标折线）
        if (coreTrack != null && coreTrack.Keys.Count >= 2)
        {
            LineRenderer lr = CreateLine("ReplayCorePath", parent, new Color(1f, 0.84f, 0.30f, 0.95f), 0.045f, coreTrack.Keys.Count);
            Vector3[] pts = new Vector3[coreTrack.Keys.Count];
            for (int i = 0; i < coreTrack.Keys.Count; i++)
                pts[i] = coreTrack.Keys[i].Center;
            lr.SetPositions(pts);
            ownedObjects.Add(lr.gameObject);

            // 2) 生成位置：金色方框 + 起点小球
            Vector3 spawnPos = coreTrack.Keys[0].Center;
            Vector3 half = coreTrack.Keys[0].Half;
            CreateBoxWire("ReplayCoreSpawnBox", parent, spawnPos, half * 1.06f, new Color(0.36f, 0.85f, 0.95f, 0.95f), 0.03f);
            GameObject dot = CreateMarkerDot("ReplayCoreSpawnDot", parent, spawnPos, new Color(0.36f, 0.85f, 0.95f, 1f), 0.14f);
            if (dot != null)
                ownedObjects.Add(dot);
        }

        // 3) 漏过点：0 平面上的红色圆环 + 线框（圆环所在的平面按实际漏过轴决定）
        Vector3 missPos = hasMissData ? coreMissPosition : Vector3.zero;
        Vector3 missHalf = hasMissData ? coreHalf : Vector3.one * 0.5f;
        int planeAxis;
        Vector3 planeHit = ProjectToZeroPlane(missPos, missHalf, out planeAxis);
        float ringRadius;
        if (planeAxis == 0)
            ringRadius = new Vector2(missHalf.y, missHalf.z).magnitude;
        else if (planeAxis == 1)
            ringRadius = new Vector2(missHalf.x, missHalf.z).magnitude;
        else
            ringRadius = new Vector2(missHalf.x, missHalf.y).magnitude;
        ringRadius = Mathf.Max(0.25f, ringRadius);

        CreateRing("ReplayMissRing", parent, planeHit, ringRadius * 1.15f, new Color(0.95f, 0.34f, 0.50f, 0.95f), 0.035f, planeAxis);
        CreateBoxWire("ReplayMissBox", parent, planeHit, missHalf * 1.05f, new Color(0.95f, 0.34f, 0.50f, 0.85f), 0.025f);
    }

    private Vector3 ProjectToZeroPlane(Vector3 center, Vector3 half, out int axis)
    {
        axis = 0;
        float dx = center.x - half.x;
        float dy = center.y - half.y;
        float dz = center.z - half.z;
        float min = Mathf.Min(dx, Mathf.Min(dy, dz));
        Vector3 p = center;
        if (Mathf.Approximately(min, dx))
        {
            axis = 0;
            p.x = 0f;
        }
        else if (Mathf.Approximately(min, dy))
        {
            axis = 1;
            p.y = 0f;
        }
        else
        {
            axis = 2;
            p.z = 0f;
        }
        return p;
    }

    /// <summary>把相机临时移到能框住整条轨迹的机位。</summary>
    private void ApplyDirectorCamera(List<FrameData> frames)
    {
        Camera cam = Camera.main;
        if (cam == null)
            return;

        if (!cameraSaved)
        {
            savedCamPos = cam.transform.position;
            savedCamRot = cam.transform.rotation;
            savedCamFov = cam.fieldOfView;
            cameraSaved = true;
        }

        Bounds bounds = new Bounds(Vector3.zero, Vector3.one * 2f);
        bool has = false;
        for (int i = 0; i < tracks.Count; i++)
        {
            GhostTrack t = tracks[i];
            for (int k = 0; k < t.Keys.Count; k++)
            {
                Bounds b = new Bounds(t.Keys[k].Center, t.Keys[k].Half * 2f);
                if (!has)
                {
                    bounds = b;
                    has = true;
                }
                else
                {
                    bounds.Encapsulate(b);
                }
            }
        }
        if (!has)
            return;

        Vector3 center = bounds.center;
        float radius = Mathf.Max(2f, bounds.extents.magnitude);

        Vector3 back = savedCamRot * Vector3.back;
        if (back.sqrMagnitude < 0.0001f)
            back = Vector3.back;
        back.Normalize();

        float fov = cam.fieldOfView > 1f ? cam.fieldOfView : 60f;
        float dist = radius / Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * 1.25f;
        dist = Mathf.Max(dist, radius * 1.6f, 6f);

        Vector3 pos = center - back * dist;
        cam.transform.position = pos;
        cam.transform.rotation = Quaternion.LookRotation(center - pos, Vector3.up);
    }

    private void RestoreCamera()
    {
        if (!cameraSaved)
            return;
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.transform.position = savedCamPos;
            cam.transform.rotation = savedCamRot;
            cam.fieldOfView = savedCamFov;
        }
        cameraSaved = false;
    }

    private GameObject visualRoot;

    private GameObject GetVisualRoot()
    {
        if (visualRoot == null)
        {
            visualRoot = new GameObject("DeathReplayVisuals");
            visualRoot.transform.SetParent(transform, false);
            ownedObjects.Add(visualRoot);
        }
        return visualRoot;
    }

    private Material CreateGhostMaterial(Color color, int renderQueueOffset)
    {
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
            shader = Shader.Find("Unlit/Color");
        if (shader == null)
            shader = Shader.Find("Standard");

        Material mat = new Material(shader);
        mat.color = color;
        mat.renderQueue = 3000 + renderQueueOffset;
        ownedMaterials.Add(mat);
        return mat;
    }

    private LineRenderer CreateLine(string name, Transform parent, Color color, float width, int count)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);

        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.positionCount = count;
        lr.startWidth = width;
        lr.endWidth = width;
        lr.startColor = color;
        lr.endColor = color;
        lr.numCapVertices = 2;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.material = CreateGhostMaterial(color, 5);
        return lr;
    }

    /// <summary>画一个 AABB 线框（12 条棱，每条棱一个 LineRenderer）。</summary>
    private void CreateBoxWire(string name, Transform parent, Vector3 center, Vector3 half, Color color, float width)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent, false);
        ownedObjects.Add(root);

        Vector3[] c = new Vector3[8];
        c[0] = center + new Vector3(-half.x, -half.y, -half.z);
        c[1] = center + new Vector3(half.x, -half.y, -half.z);
        c[2] = center + new Vector3(half.x, -half.y, half.z);
        c[3] = center + new Vector3(-half.x, -half.y, half.z);
        c[4] = center + new Vector3(-half.x, half.y, -half.z);
        c[5] = center + new Vector3(half.x, half.y, -half.z);
        c[6] = center + new Vector3(half.x, half.y, half.z);
        c[7] = center + new Vector3(-half.x, half.y, half.z);

        int[,] edges = new int[12, 2]
        {
            {0,1},{1,2},{2,3},{3,0},
            {4,5},{5,6},{6,7},{7,4},
            {0,4},{1,5},{2,6},{3,7}
        };

        for (int i = 0; i < 12; i++)
        {
            LineRenderer lr = CreateLine(name + "_E" + i, root.transform, color, width, 2);
            lr.useWorldSpace = true;
            lr.SetPosition(0, c[edges[i, 0]]);
            lr.SetPosition(1, c[edges[i, 1]]);
        }
    }

    /// <summary>画一个圆环，圆环所在平面由 axis 决定（0=YZ 平面 / 1=XZ 平面 / 2=XY 平面）。</summary>
    private void CreateRing(string name, Transform parent, Vector3 center, float radius, Color color, float width, int axis)
    {
        const int segments = 64;
        LineRenderer lr = CreateLine(name, parent, color, width, segments + 1);
        Vector3[] pts = new Vector3[segments + 1];
        for (int i = 0; i <= segments; i++)
        {
            float a = (float)i / segments * Mathf.PI * 2f;
            float u = Mathf.Cos(a) * radius;
            float v = Mathf.Sin(a) * radius;
            if (axis == 0)
                pts[i] = center + new Vector3(0f, u, v);
            else if (axis == 1)
                pts[i] = center + new Vector3(u, 0f, v);
            else
                pts[i] = center + new Vector3(u, v, 0f);
        }
        lr.SetPositions(pts);
        ownedObjects.Add(lr.gameObject);
    }

    private GameObject CreateMarkerDot(string name, Transform parent, Vector3 pos, Color color, float size)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * size;

        Collider col = go.GetComponent<Collider>();
        if (col != null)
        {
            col.enabled = false;
            Destroy(col);
        }
        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            mr.sharedMaterial = CreateGhostMaterial(color, 6);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }
        return go;
    }

    // ==================== 回放推进 ====================

    private void EvaluateReplay()
    {
        for (int i = 0; i < tracks.Count; i++)
        {
            GhostTrack track = tracks[i];
            if (track.Go == null)
                continue;

            List<TrackKey> keys = track.Keys;
            while (track.Cursor + 1 < keys.Count && keys[track.Cursor + 1].Time <= replayTime)
                track.Cursor++;

            if (track.Cursor >= keys.Count)
            {
                track.Go.SetActive(false);
                continue;
            }

            TrackKey k0 = keys[track.Cursor];
            if (k0.Time > replayTime + 0.0005f)
            {
                track.Go.SetActive(false);
                continue;
            }

            Vector3 center = k0.Center;
            Vector3 half = k0.Half;

            if (track.Cursor + 1 < keys.Count)
            {
                TrackKey k1 = keys[track.Cursor + 1];
                float span = k1.Time - k0.Time;
                float a = span > 0.0001f ? Mathf.Clamp01((replayTime - k0.Time) / span) : 1f;
                center = Vector3.Lerp(k0.Center, k1.Center, a);
                half = Vector3.Lerp(k0.Half, k1.Half, a);
            }

            track.Go.SetActive(true);
            track.Go.transform.position = center;
            track.Go.transform.localScale = half * 2f;

            if (track.IsCore && track.Material != null)
            {
                Color c = track.Material.color;
                float pulse = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 7f);
                c.a = coreGhostAlpha * pulse;
                track.Material.color = c;
            }
        }

        if (progressFill != null)
        {
            float ratio = replayDuration > 0.0001f ? Mathf.Clamp01(replayTime / replayDuration) : 1f;
            progressFill.rectTransform.anchorMax = new Vector2(ratio, 1f);
        }

        if (timeText != null)
            timeText.text = replayTime.ToString("F2") + "s / " + replayDuration.ToString("F2") + "s";
    }

    private void RestartReplay()
    {
        replayTime = 0f;
        replayFinished = false;
        replayPaused = false;
        for (int i = 0; i < tracks.Count; i++)
            tracks[i].Cursor = 0;
        finishedRealTime = -1f;
        EvaluateReplay();
        UpdateUiState();
    }

    private void MarkReplayFinished()
    {
        if (replayFinished)
            return;
        replayFinished = true;
        finishedRealTime = Time.unscaledTime;
        if (stateText != null)
            stateText.text = Localization.Pick("回放结束（即将进入结算面板）", "Replay finished");
    }

    private void UpdateUiState()
    {
        if (stateText == null)
            return;
        if (replayFinished)
            stateText.text = Localization.Pick("回放结束", "Replay finished");
        else if (replayPaused)
            stateText.text = Localization.Pick("已暂停（空格继续）", "Paused (Space)");
        else
            stateText.text = Localization.Pick("播放中（空格暂停 / R 重播 / F9 关闭）", "Playing (Space / R / F9)");
    }

    /// <summary>关闭回放并清理全部临时物体（showResultPanel=true 时立即显示结算面板）。</summary>
    private void CloseReplay(bool showResultPanel)
    {
        bool wasManual = manualReplay;
        CleanupReplayVisuals();
        replayActive = false;
        replayPaused = false;
        replayFinished = false;
        manualReplay = false;
        finishedRealTime = -1f;

        if (wasManual && timeScaleBeforeReplay > 0f)
            Time.timeScale = timeScaleBeforeReplay;

        if (showResultPanel)
            ShowGameOverPanel(true);
    }

    private void CleanupReplayVisuals()
    {
        for (int i = 0; i < tracks.Count; i++)
        {
            if (tracks[i].Go != null)
                Destroy(tracks[i].Go);
            tracks[i].Go = null;
        }
        tracks.Clear();

        for (int i = 0; i < ownedObjects.Count; i++)
        {
            if (ownedObjects[i] != null)
                Destroy(ownedObjects[i]);
        }
        ownedObjects.Clear();

        for (int i = 0; i < ownedMaterials.Count; i++)
        {
            if (ownedMaterials[i] != null)
                Destroy(ownedMaterials[i]);
        }
        ownedMaterials.Clear();

        visualRoot = null;
        ShowLiveBlocks();
        RestoreCamera();

        if (uiRoot != null)
        {
            Destroy(uiRoot);
            uiRoot = null;
            diagText = null;
            timeText = null;
            stateText = null;
            titleText = null;
            progressFill = null;
        }
    }

    private readonly List<Renderer> hiddenRenderers = new List<Renderer>();

    /// <summary>回放开始：暂时隐藏场上真实方块，避免与鬼影重影（只切 Renderer.enabled，可完整恢复）。</summary>
    private void HideLiveBlocks()
    {
        hiddenRenderers.Clear();
        FlyingBlockSpawner sp = FlyingBlockSpawner.Instance;
        if (sp == null)
            return;

        List<FlyingBlock> blocks = sp.ActiveBlocks;
        for (int i = 0; i < blocks.Count; i++)
        {
            if (blocks[i] == null)
                continue;
            Renderer[] rs = blocks[i].GetComponentsInChildren<Renderer>(true);
            for (int k = 0; k < rs.Length; k++)
            {
                if (rs[k] == null || !rs[k].enabled)
                    continue;
                hiddenRenderers.Add(rs[k]);
                rs[k].enabled = false;
            }
        }
    }

    private void ShowLiveBlocks()
    {
        for (int i = 0; i < hiddenRenderers.Count; i++)
        {
            if (hiddenRenderers[i] != null)
                hiddenRenderers[i].enabled = true;
        }
        hiddenRenderers.Clear();
    }

    /// <summary>回放期间隐藏结算面板，让 3D 鬼影可见（结算面板的全屏遮罩会挡住场景）。</summary>
    private void ShowGameOverPanel(bool show)
    {
        LivesManager lives = LivesManager.Instance;
        if (lives == null)
            lives = FindObjectOfType<LivesManager>();
        if (lives != null)
            lives.SetGameOverPanelVisible(show);
    }

    /// <summary>外部（重开 / 回主页）调用：彻底停止回放并恢复现场。</summary>
    public static void StopAndClear()
    {
        DeathReplayController inst = Instance;
        if (inst == null)
            return;
        inst.pendingReplay = false;
        inst.gameOverHold = false;
        if (inst.replayActive)
            inst.CloseReplay(false);
        else
            inst.CleanupReplayVisuals();
        inst.ClearHistory();
    }

    /// <summary>清空环形缓冲与射击记录：避免上一局（或上一关）的数据混进本次回放。</summary>
    private void ClearHistory()
    {
        if (ring != null)
        {
            for (int i = 0; i < ring.Length; i++)
            {
                ring[i].Count = 0;
                ring[i].Time = -9999f;
            }
        }
        ringCursor = 0;
        shots.Clear();
        idType.Clear();
        hasMissData = false;
    }

    // ==================== UI ====================

    private void BuildUI()
    {
        EnsureEventSystem();

        if (uiRoot != null)
        {
            uiRoot.SetActive(true);
            return;
        }

        uiRoot = new GameObject("DeathReplayCanvas");
        uiRoot.transform.SetParent(transform, false);

        Canvas canvas = uiRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 300;

        CanvasScaler scaler = uiRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        uiRoot.AddComponent<UIFitScreen>();
        uiRoot.AddComponent<GraphicRaycaster>();

        // 顶部标题
        titleText = CreateText("ReplayTitle", uiRoot.transform,
            Localization.Pick("死亡回放 / 漏过金块诊断", "DEATH REPLAY / CORE MISS"), 30, UITheme.AlertBright, TextAnchor.MiddleLeft);
        titleText.fontStyle = FontStyle.Bold;
        Place(titleText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(56f, -40f), new Vector2(900f, 44f));

        // 左侧诊断面板
        Image panel = CreatePanel("ReplayDiagPanel", uiRoot.transform, UITheme.PanelDeep);
        RectTransform panelRt = panel.rectTransform;
        Place(panelRt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(56f, -96f), new Vector2(700f, 470f));

        Image border = CreatePanel("ReplayDiagBorder", panelRt, UITheme.Hairline);
        Place(border.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(700f, 2f));

        diagText = CreateText("ReplayDiagText", panelRt, BuildDiagnosisText(), 20, UITheme.TextPrimary, TextAnchor.UpperLeft);
        diagText.lineSpacing = 1.35f;
        diagText.horizontalOverflow = HorizontalWrapMode.Wrap;
        diagText.verticalOverflow = VerticalWrapMode.Overflow;
        Place(diagText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -22f), new Vector2(652f, 420f));

        // 底部时间轴
        Image barBg = CreatePanel("ReplayTimelineBg", uiRoot.transform, UITheme.PanelSunk);
        Place(barBg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 188f), new Vector2(1200f, 10f));

        Image fill = CreatePanel("ReplayTimelineFill", barBg.rectTransform, UITheme.Accent);
        progressFill = fill;
        RectTransform fillRt = fill.rectTransform;
        fillRt.anchorMin = new Vector2(0f, 0f);
        fillRt.anchorMax = new Vector2(0f, 1f);
        fillRt.pivot = new Vector2(0f, 0.5f);
        fillRt.offsetMin = Vector2.zero;
        fillRt.offsetMax = Vector2.zero;

        timeText = CreateText("ReplayTimeText", uiRoot.transform, "0.00s / 0.00s", 20, UITheme.TextSub, TextAnchor.MiddleLeft);
        Place(timeText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-540f, 158f), new Vector2(420f, 30f));

        stateText = CreateText("ReplayStateText", uiRoot.transform, "", 19, UITheme.TextMuted, TextAnchor.MiddleRight);
        Place(stateText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(300f, 158f), new Vector2(680f, 30f));

        CreateButton("ReplayAgainBtn", uiRoot.transform, Localization.Pick("重播 (R)", "Replay (R)"),
            new Vector2(-190f, 96f), new Vector2(240f, 56f), UITheme.Accent, RestartReplay);

        CreateButton("ReplayCloseBtn", uiRoot.transform, Localization.Pick("结束回放", "Close"),
            new Vector2(190f, 96f), new Vector2(240f, 56f), UITheme.PanelRaised, delegate { CloseReplay(!manualReplay); });

        // 图例
        Text legend = CreateText("ReplayLegend", uiRoot.transform,
            Localization.Pick(
                "金色线 = 金块飞行路径　青色框 = 生成位置　红色框/环 = 漏过点",
                "Gold line = core path   Cyan box = spawn   Red = miss point"),
            18, UITheme.TextMuted, TextAnchor.MiddleLeft);
        Place(legend.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(58f, -530f), new Vector2(900f, 30f));
    }

    private void EnsureEventSystem()
    {
        if (FindObjectOfType<EventSystem>() != null)
            return;
        GameObject go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
        go.AddComponent<StandaloneInputModule>();
    }

    private static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    private Text CreateText(string name, Transform parent, string content, int size, Color color, TextAnchor anchor)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Text t = go.AddComponent<Text>();
        t.text = content;
        // 字体按内容加载：中文文案需要中文字体，纯英文文案用默认字体
        t.font = UIFontHelper.LoadForText(content, size);
        t.fontSize = size;
        t.color = color;
        t.alignment = anchor;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.supportRichText = false;
        return t;
    }

    private Image CreatePanel(string name, Transform parent, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private void CreateButton(string name, Transform parent, string label, Vector2 pos, Vector2 size, Color bg, UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);

        Image img = go.AddComponent<Image>();
        img.color = bg;
        img.raycastTarget = true;

        Button btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);

        Text t = CreateText(name + "_Label", go.transform, label, 22, bg == UITheme.Accent ? UITheme.OnAccent : UITheme.TextPrimary, TextAnchor.MiddleCenter);
        Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);

        RectTransform rt = go.GetComponent<RectTransform>();
        Place(rt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), pos, size);
    }

    // ==================== 诊断文本 ====================

    private string BuildDiagnosisText()
    {
        if (!hasMissData)
        {
            return Localization.Pick(
                "未捕获到金块漏过数据（本局判负可能来自生命耗尽或运行时错误）。\n仍可回看最后数秒的场上情况。",
                "No core miss captured. Replaying last seconds anyway.");
        }

        bool zh = Localization.IsChinese;
        string nl = "\n";
        string text = "";

        string typeName = zh ? BlockTypeCatalog.GetNameZh(coreType) : BlockTypeCatalog.GetNameEn(coreType);

        if (zh)
        {
            text += "漏过方块：" + typeName + "（重要方块，漏过即判负）" + nl;
            text += "出现时刻：漏过前 " + coreLifeSeconds.ToString("F2") + "s，生成于 (" +
                    coreSpawnPosition.x.ToString("F2") + ", " + coreSpawnPosition.y.ToString("F2") + ", " +
                    coreSpawnPosition.z.ToString("F2") + ")" + nl;
            text += "运动方向：" + AxisOfTravel(coreMoveDir) + "，速度 " + coreSpeed.ToString("F2") + " u/s" + nl;
            if (distanceOneSecondBefore >= 0f)
                text += "漏过前 1.0s 距 0 平面：" + distanceOneSecondBefore.ToString("F2") + nl;
            else
                text += "漏过前 1.0s 距 0 平面：数据不足（该块存活不足 1s）" + nl;
            text += "瞄准记录：" + BuildAimLineZh() + nl;
            text += "视线前方：" + (string.IsNullOrEmpty(blockerSummary) ? "最近一次指向时前方无其它方块" : blockerSummary) + nl;
            text += "结论：" + BuildConclusionZh() + nl;
        }
        else
        {
            text += "Block: " + typeName + " (critical, miss = defeat)" + nl;
            text += "Spawned: " + coreLifeSeconds.ToString("F2") + "s before miss at (" +
                    coreSpawnPosition.x.ToString("F2") + ", " + coreSpawnPosition.y.ToString("F2") + ", " +
                    coreSpawnPosition.z.ToString("F2") + ")" + nl;
            text += "Travel: " + AxisOfTravel(coreMoveDir) + " @ " + coreSpeed.ToString("F2") + " u/s" + nl;
            if (distanceOneSecondBefore >= 0f)
                text += "Distance to zero plane 1.0s before miss: " + distanceOneSecondBefore.ToString("F2") + nl;
            else
                text += "Distance to zero plane 1.0s before miss: n/a (lived < 1s)" + nl;
            text += "Aim: " + BuildAimLineEn() + nl;
            text += "In line of fire: " + (string.IsNullOrEmpty(blockerSummary) ? "nothing in front at last aim" : blockerSummary) + nl;
            text += "Conclusion: " + BuildConclusionEn() + nl;
        }

        return text;
    }

    private string BuildAimLineZh()
    {
        if (aimPointFrames == 0 && aimNearFrames == 0)
        {
            return bestAimAngle >= 179f
                ? "炮台从未指向该方向（缓冲内无瞄准记录）"
                : "从未真正指向，最近偏离 " + bestAimAngle.ToString("F1") + "°";
        }

        string s = "";
        if (aimPointFrames > 0)
            s += "有 " + aimPointFrames + " 帧射线穿过方块主体";
        else
            s += "从未穿过方块主体，但有 " + aimNearFrames + " 帧擦边指向";

        s += "，最近一次在漏过前 " + lastAimAgo.ToString("F2") + "s，最小偏离 " + bestAimAngle.ToString("F1") + "°";
        return s;
    }

    private string BuildAimLineEn()
    {
        if (aimPointFrames == 0 && aimNearFrames == 0)
        {
            return bestAimAngle >= 179f
                ? "never aimed (no aim data in buffer)"
                : "never aimed, closest " + bestAimAngle.ToString("F1") + " deg off";
        }

        string s = aimPointFrames > 0
            ? aimPointFrames + " frames crossed its body"
            : "no direct hit, " + aimNearFrames + " grazing frames";

        s += ", last " + lastAimAgo.ToString("F2") + "s before miss, min offset " + bestAimAngle.ToString("F1") + " deg";
        return s;
    }

    private string BuildConclusionZh()
    {
        if (aimPointFrames > 0)
            return "炮台确实曾把瞄准线对准该块主体，但到漏过都没击毁：射击被冷却、其它目标或优先级挤占，建议检查开火节流与目标排序";

        if (aimNearFrames > 0)
            return "炮台只在最后时刻" + lastAimAgo.ToString("F2") + "s 前接近指向它，来不及击毁；建议对金块提前射击";

        if (bestAimAngle < 90f)
            return "炮台方向靠近但始终未对准该块（偏离 " + bestAimAngle.ToString("F1") + "°），检查代码中的目标筛选条件";

        return "炮台全程未指向该块（最小偏离 " + bestAimAngle.ToString("F1") + "°），属于目标筛选直接漏判，检查金块识别与优先级";
    }

    private string BuildConclusionEn()
    {
        if (aimPointFrames > 0)
            return "aim ray did cross the block body but it was never destroyed: shots were consumed by cooldown/other targets, check fire throttling and priority";

        if (aimNearFrames > 0)
            return "turret only got close " + lastAimAgo.ToString("F2") + "s before the miss; shoot core earlier";

        if (bestAimAngle < 90f)
            return "turret aimed near but never at it (" + bestAimAngle.ToString("F1") + " deg off); check target filtering";

        return "turret never aimed at it (" + bestAimAngle.ToString("F1") + " deg min); core detection/filtering missed it";
    }
}
