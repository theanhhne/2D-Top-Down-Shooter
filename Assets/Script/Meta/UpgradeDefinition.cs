using System;
using UnityEngine;

/// Mô tả một dòng nâng cấp trong màn Upgrade.
/// Giá mua cấp tiếp theo = baseCost + costStep * cấpHiệnTại.
/// Giá trị chỉ số ở cấp L = baseValue + bonusPerLevel * L.
[Serializable]
public class UpgradeDefinition
{
    public string id;
    public string displayName;
    public string description;
    public Sprite icon;

    public int maxLevel = 5;
    public int baseCost = 50;
    public int costStep = 50;

    public float baseValue;
    public float bonusPerLevel;
    public string valueFormat = "0";
    public string unit = "";

    public int GetCost(int currentLevel) => baseCost + costStep * currentLevel;

    public float GetValue(int level) => baseValue + bonusPerLevel * Mathf.Clamp(level, 0, maxLevel);

    public string FormatValue(int level) => GetValue(level).ToString(valueFormat) + unit;
}
