using UnityEngine;

/// <summary>
/// 方块类型图鉴（类型 → 颜色 / 短标签 / 中英文名称 / 中英文说明 / HUD 提示）的唯一数据出口。
///   - 颜色：FlyingBlock.GetTypeColor 直接委托本类，所有方块体色只在这里改；
///   - 短标签：FlyingBlock.GetTypeText 委托本类，HUD、TowerObjectInfo.Type（用户代码里比较的字符串）、
///     日志统一用同一套大写英文标签（ATTACK / BOMB / SPLIT / CORE / SPEED）；
///   - 说明文案：Level 2 - Part 1 方块图鉴页（BlockIntroController）与本类共用同一份措辞，
///     避免图鉴里说的和实际规则不一致；
///   - HUD 提示：准心指向方块时在类型后面追加的极短标记（ [MUST HIT] / [SPLITS] / [SLOW-MO] ），
///     保证玩家不翻图鉴也能立刻判断该不该打。
/// 规则要点：
///   ATTACK 红块 —— 会扣分，血 1~6；
///   HEAL   绿块 —— 血固定 1，击毁回复 1 点生命（上限 5 点），漏过无惩罚；
///   BOMB   蓝块 —— 血固定 1，击毁不加分但扣 1 点生命，漏过静默消失，主要作用是挡住激光；
///   SPLIT  紫块 —— 一击打碎，裂成 3 个小紫块继续飞（碎块不会再分裂）；
///   CORE   金块 —— 必须命中，漏过 0 平面直接 GAME OVER；
///   SPEED  青块 —— 本体飞得更快，被击毁后全场进入慢动作（默认约 2.5 秒）。
/// </summary>
public static class BlockTypeCatalog
{
    /// <summary>类型颜色（方块体主色；受击变暗由 FlyingBlock.ReapplyColor 在此色基础上压暗）。</summary>
    public static Color GetColor(FlyingBlock.BlockType type)
    {
        switch (type)
        {
            case FlyingBlock.BlockType.Attack: return new Color(1f, 0.25f, 0.25f);      // 红
            case FlyingBlock.BlockType.Heal:   return new Color(0.25f, 1f, 0.35f);      // 绿（兼容保留）
            case FlyingBlock.BlockType.Bomb:   return new Color(0.25f, 0.45f, 1f);      // 蓝
            case FlyingBlock.BlockType.Split:  return new Color(0.72f, 0.30f, 1f);      // 紫
            case FlyingBlock.BlockType.Core:   return new Color(1f, 0.78f, 0.12f);      // 金
            case FlyingBlock.BlockType.Speed:  return new Color(0.20f, 0.92f, 0.95f);   // 青
            default: return Color.white;
        }
    }

    /// <summary>类型短标签（HUD / TowerObjectInfo.Type / 日志统一使用）。</summary>
    public static string GetTag(FlyingBlock.BlockType type)
    {
        switch (type)
        {
            case FlyingBlock.BlockType.Attack: return "ATTACK";
            case FlyingBlock.BlockType.Heal:   return "HEAL";
            case FlyingBlock.BlockType.Bomb:   return "BOMB";
            case FlyingBlock.BlockType.Split:  return "SPLIT";
            case FlyingBlock.BlockType.Core:   return "CORE";
            case FlyingBlock.BlockType.Speed:  return "SPEED";
            default: return "UNKNOWN";
        }
    }

    /// <summary>类型中文名（图鉴 / 提示文案用）。</summary>
    public static string GetNameZh(FlyingBlock.BlockType type)
    {
        switch (type)
        {
            case FlyingBlock.BlockType.Attack: return "攻击块";
            case FlyingBlock.BlockType.Heal:   return "恢复块";
            case FlyingBlock.BlockType.Bomb:   return "炸弹块";
            case FlyingBlock.BlockType.Split:  return "分裂块";
            case FlyingBlock.BlockType.Core:   return "重要块";
            case FlyingBlock.BlockType.Speed:  return "变速块";
            default: return "未知块";
        }
    }

    /// <summary>类型英文名（图鉴用）。</summary>
    public static string GetNameEn(FlyingBlock.BlockType type)
    {
        switch (type)
        {
            case FlyingBlock.BlockType.Attack: return "Attack block";
            case FlyingBlock.BlockType.Heal:   return "Heal block";
            case FlyingBlock.BlockType.Bomb:   return "Bomb block";
            case FlyingBlock.BlockType.Split:  return "Split block";
            case FlyingBlock.BlockType.Core:   return "Core block";
            case FlyingBlock.BlockType.Speed:  return "Speed block";
            default: return "Unknown block";
        }
    }

    /// <summary>一句话中文说明（图鉴正文 / 关卡提示共用）。</summary>
    public static string GetHintZh(FlyingBlock.BlockType type)
    {
        switch (type)
        {
            case FlyingBlock.BlockType.Attack:
                return "红色攻击块：血 1~6，击毁按体积 + 血量加分；漏过基地会扣分。";
            case FlyingBlock.BlockType.Heal:
                return "绿色恢复块：血固定 1，击毁回复 1 点生命（上限 5 点），漏过没有任何惩罚。";
            case FlyingBlock.BlockType.Bomb:
                return "蓝色炸弹块：血固定 1，击毁不加分但扣 1 点生命；漏过静默消失，但它会挡住你的激光。";
            case FlyingBlock.BlockType.Split:
                return "紫色分裂块：一击打碎，裂成 3 个小紫块继续飞来，碎块不会再分裂。";
            case FlyingBlock.BlockType.Core:
                return "金色重要块：必须命中，漏过 0 平面直接 GAME OVER。";
            case FlyingBlock.BlockType.Speed:
                return "青色变速块：本体飞得更快，击毁后全场慢动作约 2.5 秒。";
            default:
                return "未知类型。";
        }
    }

    /// <summary>一句话英文说明（图鉴正文 / 关卡提示共用）。</summary>
    public static string GetHintEn(FlyingBlock.BlockType type)
    {
        switch (type)
        {
            case FlyingBlock.BlockType.Attack:
                return "Red attack block: 1-6 hp, pays score by volume and hp; leaking to the base costs score.";
            case FlyingBlock.BlockType.Heal:
                return "Green heal block: hp fixed at 1, killing it restores 1 life (max 5); leaking costs nothing.";
            case FlyingBlock.BlockType.Bomb:
                return "Blue bomb block: hp fixed at 1, killing it costs 1 life and gives no score; leaking is silent, but it blocks your laser.";
            case FlyingBlock.BlockType.Split:
                return "Purple split block: one hit shatters it into 3 small purple blocks that keep flying.";
            case FlyingBlock.BlockType.Core:
                return "Gold core block: it must be hit - missing it at the zero plane is an instant GAME OVER.";
            case FlyingBlock.BlockType.Speed:
                return "Cyan speed block: it flies faster, and destroying it slows the whole field for about 2.5 seconds.";
            default:
                return "Unknown type.";
        }
    }

    /// <summary>准心 HUD 上追加的极短提示标记（无特殊规则的类型返回空串）。</summary>
    public static string GetHudHint(FlyingBlock.BlockType type)
    {
        switch (type)
        {
            case FlyingBlock.BlockType.Core:  return "  [MUST HIT]";
            case FlyingBlock.BlockType.Heal:  return "  [HEAL +1]";
            case FlyingBlock.BlockType.Split: return "  [SPLITS x3]";
            case FlyingBlock.BlockType.Speed: return "  [SLOW-MO]";
            default: return string.Empty;
        }
    }

    /// <summary>击毁该类型的额外奖励分（在基础分 / 体积分 / 血量分之上叠加）。</summary>
    public static int GetKillBonus(FlyingBlock.BlockType type)
    {
        switch (type)
        {
            case FlyingBlock.BlockType.Core:  return 40; // 重要块：打中是本分，给足正反馈
            case FlyingBlock.BlockType.Split: return 8;  // 分裂块：本体 + 每个碎块各算一次
            case FlyingBlock.BlockType.Speed: return 10; // 变速块：额外奖励慢动作收益
            case FlyingBlock.BlockType.Heal:  return 6;  // 恢复块：回血之外再给一点分，鼓励顺手打掉
            default: return 0;
        }
    }

    /// <summary>是否重要块（漏过即判负）。</summary>
    public static bool IsCore(FlyingBlock.BlockType type)
    {
        return type == FlyingBlock.BlockType.Core;
    }

    /// <summary>是否炸弹块（击毁零分、扣生命值）。</summary>
    public static bool IsBomb(FlyingBlock.BlockType type)
    {
        return type == FlyingBlock.BlockType.Bomb;
    }

    /// <summary>是否变速块（击毁触发全场慢动作）。</summary>
    public static bool IsSpeed(FlyingBlock.BlockType type)
    {
        return type == FlyingBlock.BlockType.Speed;
    }

    /// <summary>漏过 0 平面时是否按剩余体积扣分（红块与紫块同规则；金块走判负，蓝块青块静默清除）。</summary>
    public static bool IsLeakPenalized(FlyingBlock.BlockType type)
    {
        return type == FlyingBlock.BlockType.Attack || type == FlyingBlock.BlockType.Split;
    }
}
