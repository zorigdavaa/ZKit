using UnityEngine;
using UnityEngine.SceneManagement;
using ZKitSDK;

public class Demo : MonoBehaviour
{
    [SerializeField] private GameObject m_RewardedAdFeedbackText;
    [SerializeField] private RectTransform m_BannerPlaceholder;

    private void Start()
    {
        HideRewardedAdSuccessFeedback();

        ZKit.ShowBanner();
    }

    public void CallInterstitialAd()
    {
        ZKit.ShowInterstitial("demoInterstitial", () =>
        {
            Debug.Log("Interstitial displayed");
        });
    }

    public void CallRewardedVideoAd()
    {
        ZKit.ShowRewardedVideo("DemoAd", (isSuccess) =>
        {
            if (isSuccess)
            {
                m_RewardedAdFeedbackText.SetActive(true);
                Invoke("HideRewardedAdSuccessFeedback", 2f);
            }
            else
            {
                Debug.Log("Rewarded ad failed");
            }
        });
    }

    private void HideRewardedAdSuccessFeedback()
    {
        m_RewardedAdFeedbackText.SetActive(false);
    }

    public void ReloadScene()
    {
        SceneManager.LoadScene(gameObject.scene.buildIndex);
    }
}
