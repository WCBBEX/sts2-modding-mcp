using System;
using System.Collections.Generic;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;

namespace MCPTest;

/// <summary>
/// 游戏 API 版本差异兼容层。
///
/// 上游仓库 (elliotttate/sts2-modding-mcp) 的代码面向 2026-03 之后的游戏 API，
/// 本分支适配 Slay the Spire 2 v0.111.0 (2026-08-13)。
/// 所有版本差异都集中在这一个文件里，方便后续跟进游戏新版本。
/// </summary>
internal static class GameCompat
{
    /// <summary>
    /// 游戏各版本之间被改名或删除的 Hook 名称映射。
    /// 键是上游使用的 Hook 名，值是在当前游戏版本里的替代名（按优先级排列）。
    /// 补丁器找不到主目标时会依次尝试这些替代名。
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string[]> HookAliases =
        new Dictionary<string, string[]>
        {
            // v0.111.0 没有 PlayPhase 概念，回合阶段拆成 Side Turn 系列。
            ["BeforePlayPhaseStart"] = new[] { "AfterPlayerTurnStart" },
            ["BeforeTurnEnd"] = new[] { "BeforeSideTurnEnd" },
            ["AfterTurnEnd"] = new[] { "AfterSideTurnEnd" },
        };

    /// <summary>
    /// 取某个 Hook 名在当前游戏版本中的替代名列表。
    /// </summary>
    public static IReadOnlyList<string> GetAlternateHookNames(string hookName)
    {
        return HookAliases.TryGetValue(hookName, out var aliases) ? aliases : Array.Empty<string>();
    }

    /// <summary>
    /// v0.111.0 的 CombatManager 没有 IsPlayPhase 属性。
    /// 玩家真正能出牌的阶段由 PlayerCombatState.Phase == PlayerTurnPhase.Play 判定，
    /// 同时要求当前回合归属玩家方（否则处于敌方回合）。
    /// </summary>
    public static bool IsPlayPhase(this CombatManager cm)
    {
        CombatState? state = cm.DebugOnlyGetState();
        if (state == null)
            return false;

        if (state.CurrentSide != CombatSide.Player)
            return false;

        foreach (Player player in state.Players)
        {
            if (player.PlayerCombatState?.Phase == PlayerTurnPhase.Play)
                return true;
        }

        return false;
    }
}
