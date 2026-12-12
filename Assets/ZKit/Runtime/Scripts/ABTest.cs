using System;
using System.Collections.Generic;
using ZKitSDK;
using UnityEngine;

public class ABTest
{
    public const string ControlGroupName = "control";

    public string Key { get; private set; }
    public List<string> Variants { get; private set; }
    public string AssignedVariant { get; private set; }

    public bool IsControlGroup => AssignedVariant == ControlGroupName;
    public int VariantIndex => Variants.IndexOf(AssignedVariant);
    public int VariantCount => Variants.Count;
    public bool IsIndexOfVariant(int index) => VariantIndex == index;

    public ABTest(string key, List<string> variants, string defaultVariant = ControlGroupName)
    {
        Key = key;

        var list = new List<string> { ControlGroupName };
        foreach (var v in variants)
        {
            if (v != ControlGroupName && !list.Contains(v))
                list.Add(v);
        }
        Variants = list;

        if (!Variants.Contains(defaultVariant))
        {
            Debug.LogError($"[ABTest] Default variant '{defaultVariant}' is not in the variant list. Falling back to '{ControlGroupName}'.");
            defaultVariant = ControlGroupName;
        }

        AssignedVariant = defaultVariant;
    }

    public ABTest(string key, string bvariant, string defaultVariant = ControlGroupName)
    {
        Key = key;

        var list = new List<string>
        {
            ControlGroupName,
            bvariant
        };
        Variants = list;

        if (!Variants.Contains(defaultVariant))
        {
            Debug.LogError($"[ABTest] Default variant '{defaultVariant}' is not in the variant list. Falling back to '{ControlGroupName}'.");
            defaultVariant = ControlGroupName;
        }

        AssignedVariant = defaultVariant;
    }

    /// <summary>
    /// Assigns a variant. Returns true on success, false if the variant name is not valid.
    /// </summary>
    public bool SetVariant(string variantName)
    {
        if (!Variants.Contains(variantName))
        {
            Debug.LogError($"[ABTest] Variant '{variantName}' is not valid for experiment '{Key}'.");
            return false;
        }

        AssignedVariant = variantName;
        return true;
    }
    public void InitWithGA()
    {
#if ZKIT
        string value = GameAnalyticsSDK.GameAnalytics.GetRemoteConfigsValueAsString(Key, ControlGroupName);
        SetVariant(string.IsNullOrEmpty(value) ? ControlGroupName : value);
#endif
    }

    public void InitWithZK()
    {
        string value = ZKit.GetGAABTestingValue();
        SetVariant(string.IsNullOrEmpty(value) ? ControlGroupName : value);
    }
}