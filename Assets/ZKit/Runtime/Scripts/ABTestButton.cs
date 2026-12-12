using ZKitSDK;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Hidden QA menu for the A/B test set up with InitWithZK() (Settings.AbTestKey / Settings.ABTestValues).
/// Lives in the Resources/ZKit/ABTestTester prefab, which ZKit creates automatically (see ZkAbTestQaMenu).
/// Tap the invisible top-right button 10 times to open the menu. Further taps don't close it.
/// A chosen variant is saved as a QA override and applies on the next app start.
/// </summary>
public class ABTestButton : MonoBehaviour
{
    private const int TapsToOpen = 10;

    public int ClickCount = 0;
    public GameObject ABTestMenu;
    public GameObject buttonPf;

    private bool m_ButtonsCreated;
    private TMP_Text m_StatusText;

    // Hooked to the hidden button's onClick in the prefab.
    public void Click()
    {
        // Ignore taps while open, so an extra tap doesn't hide the menu by accident.
        if (ABTestMenu.activeSelf)
        {
            return;
        }

        ClickCount++;
        if (ClickCount >= TapsToOpen)
        {
            ClickCount = 0;
            ShowMenu();
        }
    }

    private void ShowMenu()
    {
        ABTestMenu.SetActive(true);

        if (!m_ButtonsCreated)
        {
            m_ButtonsCreated = true;
            CreateButtons();
        }

        string current = ZKit.GetGAABTestingValue();
        SetStatus($"{ZKit.Settings.AbTestKey}: {current}" +
                  (ZKit.HasGAABTestingOverride() ? " (QA override)" : ""));
    }

    private void CreateButtons()
    {
        // Menu layout: child 0 = title image with the status text, child 1 = button container.
        m_StatusText = ABTestMenu.transform.GetChild(0).GetComponentInChildren<TMP_Text>(true);
        Transform buttonsParent = ABTestMenu.transform.GetChild(1);

        foreach (string variant in ZKit.Settings.ABTestValues)
        {
            Button button = Instantiate(buttonPf, buttonsParent).GetComponent<Button>();
            button.gameObject.SetActive(true);
            button.GetComponentInChildren<TMP_Text>().text = variant;
            button.onClick.AddListener(() =>
            {
                ZKit.SetGAABTestingValue(variant);
                SetStatus($"{ZKit.Settings.AbTestKey} = {variant}\nRestart the app to apply");
            });
        }

        // The template button itself becomes the Reset button.
        buttonPf.GetComponentInChildren<TMP_Text>().text = "Reset";
        buttonPf.GetComponent<Button>().onClick.AddListener(() =>
        {
            ZKit.DeleteGAABTestingValue();
            SetStatus("QA override cleared\nRestart the app to apply");
        });
    }

    private void SetStatus(string message)
    {
        if (m_StatusText != null)
        {
            m_StatusText.text = message;
        }
    }
}
