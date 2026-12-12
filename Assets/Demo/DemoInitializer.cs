using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using ZKitSDK;

public class DemoInitializer : MonoBehaviour
{
    void Start()
    {
        ZKit.Initialize(OnReady);
    }


    void OnReady()
    {
        SceneManager.LoadScene("Demo");
        Debug.Log("On ready");
    }
}
