using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 飞行长方体生成器与全局登记表：
///   - 开局前 startDelay 秒不生成任何长方体（留出缓冲）；
///   - 定时从坐标轴边缘（x/y/z 任一轴坐标 = ±edgeExtent 的面）生成长方体，仅沿该轴朝原点移动；
///   - 生成与运动均不允许重叠：IsPositionFree 对所有活跃长方体做 AABB 相交检测；
///   - 提供 Unregister 供长方体受控销毁时注销登记。
/// </summary>
public class FlyingBlockSpawner : MonoBehaviour
{
    public static FlyingBlockSpawner Instance { get; private set; }

    [Header("生成配置")]
    [Tooltip("坐标轴边缘（长方体在该轴的面坐标 = ±edgeExtent，默认 10 与坐标轴 [-10,10] 一致）")]
    public float edgeExtent = 10f;
    [Tooltip("随机边长下限（每边 ≥ minSide，默认 0.4）")]
    public float minSide = 0.4f;
    [Tooltip("生成间隔（秒）")]
    public float spawnInterval = 0.12f;
    [Tooltip("开局延迟（秒），此期间不生成任何长方体")]
    public float startDelay = 5f;
    [Tooltip("活跃长方体数量上限（与生成间隔按同倍数放大，否则会吞掉提速后的速率）")]
    public int maxBlocks = 400;
    [Tooltip("飞行速度下限（单位/秒）：每个方块在 [下限, 上限] 内独立随机取速，不必统一")]
    public float speedMin = 0.7f;
    [Tooltip("飞行速度上限（单位/秒）：与下限拉开差距，让每块飞行速度明显不同")]
    public float speedMax = 2.2f;

    [Header("类型概率权重（运行时自动归一化到 100%）")]
    [Tooltip("攻击型（红）权重：160（在 80 基础上再翻倍；160:120 归一化后约红 57% / 蓝 43%）")]
    public int attackChance = 160;
    [Tooltip("炸弹型（蓝）权重：120（在原来 60 的基础上翻倍；可被击毁，但击毁既不加分也不扣分）")]
    public int bombChance = 120;
    [Tooltip("分裂型（紫）权重：30（激光打成 3 片小紫块继续飞，碎块不再分裂）")]
    public int splitChance = 30;
    [Tooltip("重要型（金）权重：12（漏过 0 平面直接 GAME OVER，必须优先打掉）")]
    public int coreChance = 12;
    [Tooltip("变速型（青）权重：24（本体飞得明显更快；被击毁后全场短暂慢动作）")]
    public int speedChance = 24;
    [Tooltip("恢复型（绿）权重：14（血固定 1，击毁回复 1 点生命，上限 maxLives）")]
    public int healChance = 14;

    [Header("特殊方块开关（教学关可按需关闭）")]
    [Tooltip("是否生成紫色分裂块")]
    public bool splitEnabled = true;
    [Tooltip("是否生成金色重要块（关掉后 Level 1 / Level 2 等教学关不会被强制判负）")]
    public bool coreEnabled = true;
    [Tooltip("是否生成青色变速块")]
    public bool speedEnabled = true;
    [Tooltip("是否生成绿色恢复块（只在生命系统启用的关卡有意义）")]
    public bool healEnabled = true;

    [Header("重要块（CORE）节奏保底")]
    [Tooltip("两次重要块之间的最长间隔（秒）：超时则下一次生成强制出重要块，保证压力节奏；≤0 表示关闭保底")]
    public float coreSpawnGapMax = 22f;

    [Header("分裂块（SPLIT）碎块")]
    [Tooltip("碎块速度相对原速度的下限倍率")]
    public float splitChildSpeedMin = 1.15f;
    [Tooltip("碎块速度相对原速度的上限倍率")]
    public float splitChildSpeedMax = 1.7f;

    [Header("变速块（SPEED）")]
    [Tooltip("变速块本体速度倍率（相对常规速度区间）")]
    public float speedBlockSpeedMultiplier = 1.9f;
    [Tooltip("击毁变速块后的全场速度倍率（1 = 不变，0.35 = 明显慢动作）")]
    public float slowMotionScale = 0.35f;
    [Tooltip("慢动作持续时间（真实秒，不受时间缩放影响）")]
    public float slowMotionSeconds = 2.5f;

    [Header("关卡生成开关")]
    [Tooltip("是否生成蓝色 BOMB 块：Level 0（Part 1 / Part 2）与 Level 1 / Level 2 教学关由 LevelPresentation 关闭（只出红色 ATTACK 块），仅 Level 2 - Part 2 API 课与 Level 3 完整玩法保持开启")]
    public bool bombEnabled = true;

    [Header("远古手感（Level 0 - Part 2 自由玩耍关）")]
    [Tooltip("远古纯手动版生成间隔（秒）：对齐 v0.1.1 纯鼠标点击版节奏，慢而稀疏，看得清也点得到")]
    public float legacySpawnInterval = 1.2f;
    [Tooltip("远古纯手动版飞行速度下限（单位/秒）")]
    public float legacySpeedMin = 0.5f;
    [Tooltip("远古纯手动版飞行速度上限（单位/秒）")]
    public float legacySpeedMax = 1.2f;
    [Tooltip("远古纯手动版活跃方块上限（与 v0.1.1 早期版本同量级，久玩也不会堆成一片）")]
    public int legacyMaxBlocks = 40;

    /// <summary>是否已切到远古纯手动版手感参数（由 SetLegacyManualProfile 维护）。</summary>
    public bool IsLegacyManualProfile
    {
        get { return legacyProfileApplied; }
    }

    private bool legacyProfileApplied;
    private float savedSpawnInterval;
    private float savedSpeedMin;
    private float savedSpeedMax;
    private int savedMaxBlocks;

    /// <summary>所有活跃长方体（生成器与检测器共用登记表）。</summary>
    public readonly List<FlyingBlock> ActiveBlocks = new List<FlyingBlock>();

    /// <summary>是否允许生成：主页显示期间为 false，点击关卡后由 BeginSpawning 开启。</summary>
    public bool spawningEnabled = true;

    /// <summary>
    /// 开场停顿剩余时间（真实秒，unscaledDeltaTime 计时）：&gt; 0 期间绝不生成任何长方体。
    /// 这是「进入完整玩法关先停 5 秒」的硬保证：即使其他入口把 spawningEnabled 置回 true、
    /// 或 BeginSpawning 被提前调用，Update 也会在停顿未结束时直接返回，杜绝「跳转瞬间就开始出块」。
    /// </summary>
    private float openingHoldRemain;

    /// <summary>玩家激光消灭的方块总数（受击吃光死亡计 1；教学 / 统计用）。</summary>
    public int PlayerKills { get; private set; }

    /// <summary>
    /// 全场速度倍率（1 = 正常）。由「击毁变速块」的慢动作临时压低，按真实时间自动回落。
    /// 只乘在每块的位移上，不改写各块自身的 speed 字段，因此随时间恢复后手感完全还原。
    /// </summary>
    public float GlobalSpeedScale
    {
        get { return globalSpeedScale; }
    }

    private float globalSpeedScale = 1f;
    private float slowMotionRemain;
    private float activeSlowScale = 1f;
    private float coreGapTimer;

    private float timer;
    private int nextBlockId = 1;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        timer = -startDelay; // 开局前 startDelay 秒不生成任何长方体
    }

    private void Update()
    {
        // 变速块的慢动作按真实时间衰减（暂停 / 冻结期间照常走完，不会卡在半速状态）
        UpdateSpeedScale();

        // 开场停顿优先于一切生成请求：停顿期间绝不生成（真实时间计时，E 键冻结 / 编辑器暂停期间也照常倒计时）
        if (openingHoldRemain > 0f)
        {
            openingHoldRemain -= Time.unscaledDeltaTime;
            if (openingHoldRemain < 0f)
                openingHoldRemain = 0f;
            return;
        }

        if (!spawningEnabled)
            return; // 主页显示期间不生成任何长方体

        // 重要块节奏计时：只在真正出块的阶段累加，超时后下一次生成强制出重要块
        coreGapTimer += Time.deltaTime;

        timer += Time.deltaTime;
        if (timer >= spawnInterval)
        {
            timer = 0f;
            if (ActiveBlocks.Count < maxBlocks)
                SpawnBlock();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    /// <summary>注销长方体（受控销毁流程调用）。</summary>
    public void Unregister(FlyingBlock block)
    {
        if (block != null)
            ActiveBlocks.Remove(block);
    }

    /// <summary>主页接管：暂停生成（保留当前 timer）。</summary>
    public void SuspendSpawning()
    {
        spawningEnabled = false;
    }

    /// <summary>清空场上所有活跃长方体（关卡跳转 / 重置用）。</summary>
    public void ClearAllBlocks()
    {
        for (int i = ActiveBlocks.Count - 1; i >= 0; i--)
        {
            FlyingBlock block = ActiveBlocks[i];
            if (block != null && block.gameObject != null)
                Destroy(block.gameObject);
        }
        ActiveBlocks.Clear();
        ResetSpeedScale(); // 清场同时撤销未走完的慢动作，避免跳关后仍处于减速状态
    }

    /// <summary>点击关卡后开始生成：重置开局缓冲（进游戏前 startDelay 秒不生成）。</summary>
    public void BeginSpawning()
    {
        BeginSpawning(startDelay);
    }

    /// <summary>开始生成并指定缓冲时长（教学 / 特殊关卡可缩短等待）。</summary>
    public void BeginSpawning(float delay)
    {
        if (openingHoldRemain > 0f)
            return; // 开场停顿未结束：忽略提前开始生成的请求，统一由 LevelOpeningGate 在停顿到期后开启

        spawningEnabled = true;
        timer = -Mathf.Max(0f, delay);
    }

    /// <summary>
    /// 进入开场停顿：接下来 seconds 秒（真实时间）内绝不生成任何长方体，并立即暂停生成、清零生成计时。
    /// 重复调用会以新的秒数重置计时（不会叠加、也不会缩短）。
    /// </summary>
    public void BeginOpeningHold(float seconds)
    {
        openingHoldRemain = Mathf.Max(0f, seconds);
        spawningEnabled = false;
        timer = 0f;
    }

    /// <summary>结束开场停顿（停顿到期或跳转到其他关卡时调用）。</summary>
    public void EndOpeningHold()
    {
        openingHoldRemain = 0f;
    }

    /// <summary>是否正处于开场停顿中。</summary>
    public bool IsOpeningHoldActive
    {
        get { return openingHoldRemain > 0f; }
    }

    /// <summary>玩家激光消灭计数：由 FlyingBlock 受击吃光死亡时调用。</summary>
    public void RegisterPlayerKill()
    {
        PlayerKills++;
    }

    /// <summary>清零消灭计数（教学 / 关卡重开时调用）。</summary>
    public void ResetPlayerKills()
    {
        PlayerKills = 0;
    }

    /// <summary>重置本局会话：清零消灭计数并重置方块编号（再次进入 Level 3 时调用；教学关不调用以免打断教学统计）。</summary>
    public void ResetSession()
    {
        PlayerKills = 0;
        nextBlockId = 1;
        coreGapTimer = 0f;
        ResetSpeedScale();
    }

    // ---------------- 变速块：全场慢动作 ----------------

    /// <summary>
    /// 触发全场慢动作（变速块被击毁时由 FlyingBlock 调用）。
    /// 多次触发时取更强（更慢）的倍率、取更长的剩余时长，不叠加倍率，避免连续击毁直接把游戏卡成静止。
    /// </summary>
    public void PulseSlowMotion(float scale, float seconds)
    {
        float target = Mathf.Clamp(scale, 0.05f, 1f);
        if (slowMotionRemain <= 0f)
            activeSlowScale = target;                 // 新一轮慢动作：直接用本次倍率
        else
            activeSlowScale = Mathf.Min(activeSlowScale, target); // 持续中再触发：取更慢者

        slowMotionRemain = Mathf.Max(slowMotionRemain, Mathf.Max(0f, seconds));
        globalSpeedScale = activeSlowScale;
    }

    /// <summary>清除慢动作，速度倍率立即回到 1（清场 / 跳关 / 重开时调用）。</summary>
    public void ResetSpeedScale()
    {
        slowMotionRemain = 0f;
        activeSlowScale = 1f;
        globalSpeedScale = 1f;
    }

    /// <summary>慢动作计时（真实时间）：到期即恢复 1 倍速。</summary>
    private void UpdateSpeedScale()
    {
        if (slowMotionRemain <= 0f)
        {
            if (!Mathf.Approximately(globalSpeedScale, 1f))
                ResetSpeedScale();
            return;
        }

        slowMotionRemain -= Time.unscaledDeltaTime;
        if (slowMotionRemain <= 0f)
            ResetSpeedScale();
        else
            globalSpeedScale = activeSlowScale;
    }

    /// <summary>
    /// 切换「远古纯手动版」生成手感（Level 0 - Part 2 自由玩耍关专用，幂等）：
    /// true → 把生成间隔 / 速度区间 / 活跃上限换成 v0.1.1 纯鼠标点击版的参数（慢、稀疏、上限低，纯手点才点得过来）；
    /// false → 原样还原进入前的参数，保证其它关卡（含 Level 3 完整玩法）手感完全不受影响。
    /// 由 LevelDirector 在关卡跳转时统一调用，不在各入口分散硬编码。
    /// </summary>
    public void SetLegacyManualProfile(bool legacy)
    {
        if (legacy)
        {
            if (legacyProfileApplied)
                return;

            savedSpawnInterval = spawnInterval;
            savedSpeedMin = speedMin;
            savedSpeedMax = speedMax;
            savedMaxBlocks = maxBlocks;

            spawnInterval = Mathf.Max(0.05f, legacySpawnInterval);
            speedMin = Mathf.Min(legacySpeedMin, legacySpeedMax);
            speedMax = Mathf.Max(legacySpeedMin, legacySpeedMax);
            maxBlocks = Mathf.Max(1, legacyMaxBlocks);

            legacyProfileApplied = true;
            Debug.Log("[Spawner] 已切到远古纯手动手感：间隔 " + spawnInterval + " 秒 / 速度 " + speedMin + "~" + speedMax +
                      " / 上限 " + maxBlocks + " 块。");
            return;
        }

        if (!legacyProfileApplied)
            return;

        spawnInterval = savedSpawnInterval;
        speedMin = savedSpeedMin;
        speedMax = savedSpeedMax;
        maxBlocks = savedMaxBlocks;

        legacyProfileApplied = false;
        Debug.Log("[Spawner] 已还原常规生成参数：间隔 " + spawnInterval + " 秒 / 速度 " + speedMin + "~" + speedMax +
                  " / 上限 " + maxBlocks + " 块。");
    }

    /// <summary>目标 AABB 是否与除 ignore 外的任意活跃长方体重叠（生成与运动防重叠共用）。</summary>
    public bool IsPositionFree(Vector3 center, Vector3 halfExtents, FlyingBlock ignore)
    {
        return IsPositionFree(center, halfExtents, ignore, 0);
    }

    /// <summary>
    /// 同上，但额外忽略「同一颗分裂块产生的碎块」之间的相交判定：
    /// 碎块出生时彼此紧挨，若互相阻挡会全部原地不动、永远飞不到基地也打不到。
    /// splitGroup = 0 表示不做分组忽略（普通方块）。
    /// </summary>
    public bool IsPositionFree(Vector3 center, Vector3 halfExtents, FlyingBlock ignore, int splitGroup)
    {
        for (int i = 0; i < ActiveBlocks.Count; i++)
        {
            FlyingBlock other = ActiveBlocks[i];
            if (other == null || other == ignore || other.Destroyed)
                continue;

            if (splitGroup != 0 && other.SplitGroup == splitGroup)
                continue; // 同组碎块：互不遮挡

            Vector3 oCenter = other.transform.position;
            Vector3 oHalf = other.HalfExtents;
            if (AabbOverlap(center, halfExtents, oCenter, oHalf))
                return false;
        }
        return true;
    }

    /// <summary>生成一个长方体（自动选择边缘面 / 尺寸 / 位置，并做防重叠重试）。</summary>
    public FlyingBlock SpawnBlock()
    {
        for (int attempt = 0; attempt < 50; attempt++)
        {
            Vector3 size = PickBlockSize();
            Vector3 half = size * 0.5f;

            // 选定单一轴向：生成面与该轴一致，移动方向只有该轴分量（其余轴为 0）
            int axis = Random.Range(0, 3);        // 0=x, 1=y, 2=z
            int sign = Random.Range(0, 2) == 0 ? -1 : 1; // 生成于 -1 / +1 两个面
            Vector3 spawnPos = PickEdgePosition(half, axis, sign);
            if (!IsPositionFree(spawnPos, half, null))
                continue;

            Vector3 dir = Vector3.zero;
            dir[axis] = -sign; // 指向原点：+面朝 -1 方向，-面朝 +1 方向

            GameObject go = new GameObject("FlyingBlock_" + nextBlockId, typeof(FlyingBlock));
            FlyingBlock block = go.GetComponent<FlyingBlock>();
            FlyingBlock.BlockType type = PickBlockType();
            float speed = Random.Range(speedMin, speedMax);
            if (BlockTypeCatalog.IsSpeed(type))
                speed *= Mathf.Max(1f, speedBlockSpeedMultiplier); // 变速块本体明显更快，逼玩家优先处理
            int hp = ResolveHpByType(type); // 按类型定血：BOMB / SPLIT / CORE 恒为 1，ATTACK 随机 1~6，SPEED 随机 1~3
            block.Init(type, size, spawnPos, speed, nextBlockId, dir, hp);
            if (BlockTypeCatalog.IsCore(type))
                coreGapTimer = 0f; // 已出重要块，节奏计时归零
            nextBlockId++;
            ActiveBlocks.Add(block);
            return block;
        }
        return null; // 空间不足时放弃本次生成
    }

    /// <summary>
    /// 按方块类型决定 HP（受击层数）：
    ///   - 蓝色 BOMB / 紫色 SPLIT（本体）/ 金色 CORE：HP 恒为 1，激光命中一次即整块击毁
    ///     （分裂块一击即碎并立刻裂成碎块；重要块价值在于"必须打到"，不在耐久）；
    ///   - 青色 SPEED：HP = Random.Range(1, 4)，1~3 层，打得动但要连打几发；
    ///   - 红色 ATTACK（默认）：沿用原规则 HP = Random.Range(1, 7)，1~6 层等概率随机。
    /// 该函数是 HP 赋值的唯一出口，保证各类型血量规则不会互相污染。
    /// </summary>
    private int ResolveHpByType(FlyingBlock.BlockType type)
    {
        if (type == FlyingBlock.BlockType.Bomb)
            return 1; // 蓝色阻碍块：血量恒定 1（一击即毁）
        if (type == FlyingBlock.BlockType.Split)
            return 1; // 紫色分裂块：一击即碎，随即裂成多块
        if (type == FlyingBlock.BlockType.Core)
            return 1; // 金色重要块：一击即毁（打不到才是失败条件）
        if (type == FlyingBlock.BlockType.Speed)
            return Random.Range(1, 4); // 青色变速块：1~3 层
        if (type == FlyingBlock.BlockType.Heal)
            return 1; // 绿色恢复块：一击即得，奖励不该被耐久挡在前面
        return Random.Range(1, 7); // 红色攻击块：保持原随机规则 1~6
    }

    /// <summary>
    /// 受击后创建剩余子块：保留源块类型、移动方向与原编号（击打过后编号不变），
    /// 新尺寸/新中心由切割计算给出，并继承源块初始尺寸与受击次数（形态阶段连续），
    /// 注册进全局登记表（受数量上限约束，超限返回 null）。
    /// </summary>
    public FlyingBlock CreateRemnant(FlyingBlock source, FlyingBlock.BlockType type, Vector3 newSize, Vector3 newCenter, Vector3 dir, float moveSpeed, Vector3 originSize, int hitCount, int maxHits)
    {
        if (ActiveBlocks.Count >= maxBlocks)
            return null;
        int blockId = source != null ? source.BlockId : nextBlockId; // 子块沿用源块编号，HUD 编号不随击打变化
        GameObject go = new GameObject("FlyingBlock_" + blockId, typeof(FlyingBlock));
        FlyingBlock block = go.GetComponent<FlyingBlock>();
        block.InitRemnant(type, newSize, newCenter, moveSpeed, blockId, dir, originSize, hitCount, maxHits);
        ActiveBlocks.Add(block);
        return block;
    }

    /// <summary>随机浮点边长：每边 ≥ minSide，三边和 ≤ 3（按三边和 [2, 3] 随机分配）。</summary>
    private Vector3 PickBlockSize()
    {
        float target = Random.Range(2f, 3f);         // 三边和约束，始终 ≤ 3
        float x = Random.Range(minSide, target - 2f * minSide); // 保留 y/z 各 ≥ minSide
        float y = Random.Range(minSide, target - x - minSide);  // 保留 z ≥ minSide
        float z = target - x - y;                    // 三边和 = target
        return new Vector3(x, y, z);
    }

    /// <summary>
    /// 按配置权重选择类型：红(ATTACK) / 蓝(BOMB) / 紫(SPLIT) / 金(CORE) / 青(SPEED) / 绿(HEAL)。
    /// 权重按各自 chance 求和归一化，roll 必然落在某一支内，不存在"空白区间"。
    /// 默认 160 : 120 : 30 : 12 : 24 : 14 → 红 44.4%、蓝 33.3%、紫 8.3%、金 3.3%、青 6.7%、绿 3.9%。
    /// 额外规则：
    ///   - bombEnabled = false（教学关）时只生成红色 ATTACK 块，不做任何特殊类型；
    ///   - 重要块节奏保底：coreGapTimer 超过 coreSpawnGapMax 时强制出金块，避免长时间没有"必须打"的压力块。
    /// </summary>
    private FlyingBlock.BlockType PickBlockType()
    {
        if (!bombEnabled)
            return FlyingBlock.BlockType.Attack; // 教学关 / 特殊关卡：只出红色 ATTACK 块

        if (coreEnabled && coreSpawnGapMax > 0f && coreGapTimer >= coreSpawnGapMax)
            return FlyingBlock.BlockType.Core; // 节奏保底：太久没出重要块

        int wAttack = Mathf.Max(0, attackChance);
        int wBomb = Mathf.Max(0, bombChance);
        int wSplit = splitEnabled ? Mathf.Max(0, splitChance) : 0;
        int wCore = coreEnabled ? Mathf.Max(0, coreChance) : 0;
        int wSpeed = speedEnabled ? Mathf.Max(0, speedChance) : 0;
        int wHeal = healEnabled ? Mathf.Max(0, healChance) : 0;

        int total = wAttack + wBomb + wSplit + wCore + wSpeed + wHeal;
        if (total <= 0)
            return FlyingBlock.BlockType.Attack; // 全被关掉时的兜底

        float roll = Random.Range(0f, total);
        roll -= wAttack;
        if (roll < 0f) return FlyingBlock.BlockType.Attack;
        roll -= wBomb;
        if (roll < 0f) return FlyingBlock.BlockType.Bomb;
        roll -= wSplit;
        if (roll < 0f) return FlyingBlock.BlockType.Split;
        roll -= wCore;
        if (roll < 0f) return FlyingBlock.BlockType.Core;
        roll -= wSpeed;
        if (roll < 0f) return FlyingBlock.BlockType.Speed;
        return FlyingBlock.BlockType.Heal;
    }

    /// <summary>
    /// 创建分裂块碎块（由 FlyingBlock.SplitIntoChildren 调用）：
    /// 类型仍为 Split 但标记为碎块（不再分裂），HP 恒为 1，继承源块移动方向与编号，
    /// 并写入分组号供 IsPositionFree 忽略同组遮挡。受活跃数量上限约束，超限返回 null。
    /// </summary>
    public FlyingBlock CreateSplitChild(FlyingBlock source, Vector3 childSize, Vector3 childCenter, Vector3 dir, float moveSpeed, int group)
    {
        if (ActiveBlocks.Count >= maxBlocks)
            return null;

        int blockId = source != null ? source.BlockId : nextBlockId; // 碎块沿用源块编号：HUD 上可看出是同一颗裂开的
        GameObject go = new GameObject("FlyingBlock_" + blockId, typeof(FlyingBlock));
        FlyingBlock block = go.GetComponent<FlyingBlock>();
        block.InitRemnant(FlyingBlock.BlockType.Split, childSize, childCenter, moveSpeed, blockId, dir, childSize, 0, 1);
        block.MarkAsSplitChild(group);
        ActiveBlocks.Add(block);
        return block;
    }

    /// <summary>按指定坐标轴边缘面生成点（外边缘朝内偏移半个尺寸，保证初始完全落在范围内）。</summary>
    private Vector3 PickEdgePosition(Vector3 half, int axis, int sign)
    {
        Vector3 pos = Vector3.zero;
        pos[axis] = sign * (edgeExtent - half[axis]);

        // 另外两个轴在 [-edgeExtent+half, edgeExtent-half] 内随机
        for (int i = 0; i < 3; i++)
        {
            if (i == axis)
                continue;
            float min = -edgeExtent + half[i];
            float max = edgeExtent - half[i];
            pos[i] = Random.Range(min, max);
        }
        return pos;
    }

    /// <summary>AABB 相交检测（带最小间距 margin）。</summary>
    private static bool AabbOverlap(Vector3 aCenter, Vector3 aHalf, Vector3 bCenter, Vector3 bHalf, float margin = 0.05f)
    {
        return Mathf.Abs(aCenter.x - bCenter.x) < (aHalf.x + bHalf.x + margin) &&
               Mathf.Abs(aCenter.y - bCenter.y) < (aHalf.y + bHalf.y + margin) &&
               Mathf.Abs(aCenter.z - bCenter.z) < (aHalf.z + bHalf.z + margin);
    }
}
