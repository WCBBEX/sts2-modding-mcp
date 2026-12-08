using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace {namespace}.Cards;

// v0.111.0 的游戏本体没有 Pool 特性，需要在 mod 入口显式注册：
// ModHelper.AddModelToPool(typeof({pool}), typeof({class_name}));

public sealed class {class_name} : CardModel
{{
{keywords_block}
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {{
{dynamic_vars}
    }};

    public {class_name}()
        : base({energy_cost}, CardType.{card_type}, CardRarity.{rarity}, TargetType.{target_type})
    {{
    }}

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {{
{on_play_body}
    }}
{upgrade_block}}}
