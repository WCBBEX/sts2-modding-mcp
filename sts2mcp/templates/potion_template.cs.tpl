using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.PotionPools;
using MegaCrit.Sts2.Core.Models.Potions;
using MegaCrit.Sts2.Core.ValueProps;

namespace {namespace}.Potions;

// v0.111.0 的游戏本体没有 Pool 特性，需要在 mod 入口显式注册：
// ModHelper.AddModelToPool(typeof({pool}), typeof({class_name}));

public sealed class {class_name} : PotionModel
{{
    public override PotionRarity Rarity => PotionRarity.{rarity};
    public override PotionUsage Usage => PotionUsage.{usage};
    public override TargetType TargetType => TargetType.{target_type};

    protected override IEnumerable<DynamicVar> CanonicalVars
    {{
        get
        {{
            return new DynamicVar[]
            {{
{dynamic_vars}
            }};
        }}
    }}

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {{
{on_use_body}
    }}
}}
