using System.Collections.Generic;
using ZKitSDK;
using UnityEngine;

/// <summary>
/// Example A/B test manager. Copy it into your game (with your own class name and tests); don't use it as is.
///
/// Setup:
///   1. Put the component on its own GameObject in the preload scene (the scene that calls ZKit.Initialize).
///      No IABTestManager in the preload scene = the game runs no A/B tests, and ZKit.AbTest is null.
///   2. ZKit finds it before onReady, moves it under the persistent "ZKit" object (so it survives
///      the main scene load) and calls Initialize(). Everything else on its GameObject moves with it.
///   3. In game code, after onReady:
///        ZKAbTestManagerExample.CurrentAbTest.IsControlGroup        // static tests, read directly
///        ZKit.GetAbTest&lt;ZKAbTestManagerExample&gt;()               // the instance, or null if absent
///
/// Each ABTest has a key, its variants ("control" is always variant 0) and a default variant.
/// Before Initialize(), or if a test isn't initialized there, AssignedVariant is the default variant.
/// Initialize() assigns the real variant:
///   - InitWithGA(): the GameAnalytics remote config value for the test's key. If the key is missing it
///     falls back to "control", not to the default variant. An unknown value is logged and the default kept.
///   - InitWithZK(): the QA override chosen in the ABTestButton menu, otherwise the GameAnalytics value
///     of Settings.AbTestKey (always "control" without ZKIT). Use it for the one test QA needs to switch on device.
/// </summary>
public class ZKAbTestManagerExample : MonoBehaviour, IABTestManager
{
    public ZKAbTestManagerExample Instance;
    public static ABTest TwoVariant = new ABTest("old_key", "var_b");
    // Finished test: var_c won, so it's the default. It isn't initialized below, so everyone gets var_c.
    public static ABTest ThreeVariant = new ABTest("old_key2", new List<string> { "var_b", "var_c" }, "var_c");
    public static ABTest OldAbtest = new ABTest("key1", "var_b");
    public static ABTest OldAbtest1 = new ABTest("key2", "var_b", "var_b");
    public static ABTest OldAbtest2 = new ABTest("key3", new List<string> { "var_b", "var_c" });
    public static ABTest OldAbtest3 = new ABTest("key4", new List<string> { "var_b", "var_c" }, "var_c");
    public static ABTest CurrentAbTest = new ABTest("bg_key", new List<string> { "red", "black" }, "red");
    void Awake()
    {
        Instance = this;
    }

    // How game code reads the tests. Not called by ZKit.
    public void Usage()
    {
        if (ZKAbTestManagerExample.TwoVariant.IsControlGroup)
        {
            // Control group logic
        }
        else
        {
            // Variant B logic
        }

        if (ZKAbTestManagerExample.ThreeVariant.IsIndexOfVariant(0)) // CKAbTestManager.ThreeVariant.IsControlGroup
        {
            // Control group logic
        }
        else if (ZKAbTestManagerExample.ThreeVariant.IsIndexOfVariant(1))
        {
            // Variant B logic
        }
        else if (ZKAbTestManagerExample.ThreeVariant.IsIndexOfVariant(2))
        {
            // Variant C logic
        }
    }

    // Called by ZKit once, after GameAnalytics remote configs are ready and before onReady.
    // Only tests listed here get their real variant; the others keep their default.
    public void Initialize()
    {
        OldAbtest.InitWithGA();
        OldAbtest3.InitWithGA();
        CurrentAbTest.InitWithZK();
    }
}
