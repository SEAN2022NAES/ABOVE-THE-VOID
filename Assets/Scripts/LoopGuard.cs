using System;
using System.Diagnostics;

/// <summary>
/// 用户代码死循环守卫 —— 运行时端。
/// 编译前的源码重写（CodeEditorController.InjectLoopGuards）会在每个循环体开头插一句
/// global::LoopGuard.Tick(); 本类负责那一声调用的实际判定：
///   · 只做「时间预算」判定，不做迭代计数判定（计数阈值在不同机器 / 不同循环体上必然误判）；
///   · 预算是「本帧」的：CodeEditorController 在每次调用用户代码 Run(tower) 之前调用
///     BeginFrame() 把窗口起点拨到现在，因此正常代码（单帧几毫秒）永远不会触发；
///   · 单帧内循环累计耗时超过 BudgetMilliseconds 即抛 LoopGuardException，
///     异常从用户代码里冒出来，主线程立刻回到 CodeEditorController 的 try/catch，
///     走既有 RE 链路：StopRunner() + 紫色 RE 窗口（AppendRuntimeError）+ Debug.LogError。
///     教学关（生命系统关闭）同样报 RE 并停止运行，只是不判负。
/// 说明：这是「编译期注入 + 运行期自检」，不是打断线程 —— 用户代码跑在自己的循环里，
/// 只有它自己走到 Tick() 才会被判定；因为 Tick() 插在循环体开头，最多一轮迭代就会命中。
/// </summary>
[UnityEngine.Scripting.Preserve]
public static class LoopGuard
{
    /// <summary>单帧（一次 Run 调用）内循环允许的最大累计耗时（毫秒）。取 150~250 区间的上限，兼顾误杀与手感。</summary>
    public const double BudgetMilliseconds = 250.0;

    /// <summary>Stopwatch tick → 毫秒的换算系数（跨平台安全：不用假定 Frequency 是 1000 万）。</summary>
    private static readonly double MsPerTick = 1000.0 / Stopwatch.Frequency;

    private static long windowStartTicks;
    private static bool windowOpen;
    private static int tickCount;

    /// <summary>本帧累计的 Tick() 次数（仅供调试 / 状态显示，不参与判定）。</summary>
    public static int TickCount { get { return tickCount; } }

    /// <summary>本帧预算窗口的起点（毫秒，相对 Stopwatch 起始）。调试用。</summary>
    public static double WindowStartMs
    {
        get { return windowStartTicks * MsPerTick; }
    }

    /// <summary>
    /// 每帧调用一次用户代码之前调用：把预算窗口重置为「现在」。
    /// 若漏调，Tick() 会在窗口关闭时自动补一次 BeginFrame()，行为仍然安全。
    /// </summary>
    public static void BeginFrame()
    {
        windowStartTicks = Stopwatch.GetTimestamp();
        windowOpen = true;
        tickCount = 0;
    }

    /// <summary>本帧用户代码调用结束（可选）。关闭窗口后，下次 Tick() 会重新起算。</summary>
    public static void EndFrame()
    {
        windowOpen = false;
    }

    /// <summary>
    /// 循环体安全检查点：本帧累计耗时超过预算即抛 LoopGuardException。
    /// 开销：一次 Stopwatch.GetTimestamp()（约几十纳秒），不分配内存。
    /// </summary>
    public static void Tick()
    {
        if (!windowOpen)
            BeginFrame();

        tickCount++;

        double elapsedMs = (Stopwatch.GetTimestamp() - windowStartTicks) * MsPerTick;
        if (elapsedMs <= BudgetMilliseconds)
            return;

        // 先关窗口：即使被上层 catch 后同一帧又有循环，也不会重复抛同一笔账。
        windowOpen = false;
        throw new LoopGuardException(elapsedMs, tickCount);
    }
}

/// <summary>
/// 循环守卫命中的死循环 / 超长循环异常。
/// 单独定义类型，便于 CodeEditorController 在 catch 里精准识别（并同步给生命系统按 RE 处理）。
/// 消息在构造时按当前语言生成中英文，AppendRuntimeError 直接显示即可。
/// </summary>
[UnityEngine.Scripting.Preserve]
public sealed class LoopGuardException : Exception
{
    /// <summary>本帧循环累计耗时（毫秒）。</summary>
    public readonly double ElapsedMs;

    /// <summary>触发判定时的 Tick 次数。</summary>
    public readonly int Ticks;

    public LoopGuardException(double elapsedMs, int ticks)
        : base(Localization.Pick(
            "运行时错误（RE）：单帧循环耗时已超过 " + ((int)LoopGuard.BudgetMilliseconds) +
            " ms（本帧已执行 " + ticks.ToString() + " 次循环迭代）仍未结束，判定为死循环 / 超长循环，已停止运行。" +
            "请检查 while / for / do / foreach 的退出条件（条件是否真的会变成 false，或补一个 break / return）。",
            "Runtime error (RE): one frame spent more than " + ((int)LoopGuard.BudgetMilliseconds) +
            " ms in loops (" + ticks.ToString() + " iterations) without finishing - treated as an infinite / overly long loop. Stopped. " +
            "Check the while / for / do / foreach exit condition (must actually become false, or add break / return)."))
    {
        ElapsedMs = elapsedMs;
        Ticks = ticks;
    }
}
