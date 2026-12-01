namespace RGame.RoguelikeKit
{
    public static class UiLabels
    {
        public static string Skill(string key) => key switch
        {
            "ToNearestSkill" => "脉冲刃",
            "BothSideSkill" => "双向射击",
            "BouncingSkill" => "跳弹",
            "FourCornerSkill" => "交叉火力",
            "CircularMotionSkill" => "环绕无人机",
            "CircularAttackSkill" => "脉冲环",
            "ChainSkill" => "连锁射弹",
            "ChainArc" => "连锁电弧",
            "InsideScopeSkill" => "范围打击",
            "RandomSkill" => "随机打击",
            "MoneyBag" => "金币袋",
            _ => Attribute(key)
        };

        public static string Attribute(string key) => key switch
        {
            "Might" => "伤害",
            "HPMax" => "最大生命",
            "Recovery" => "生命恢复",
            "Armor" => "护甲",
            "MoveSpeed" => "移动速度",
            "SkillSpeed" => "弹速",
            "Amount" => "投射物数量",
            "Cooldown" => "冷却",
            "Area" => "攻击范围",
            "Duration" => "持续时间",
            "Magnet" => "拾取范围",
            "Curse" => "诅咒",
            "Growth" => "经验收益",
            "Greed" => "金币收益",
            _ => key
        };
    }
}
