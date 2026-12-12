using UnityEngine;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using System;

namespace ZKitSDK
{
    public class ZkUnityGamingServiceObject : MonoBehaviour
    {
        private readonly string environment = "production";

        public async void Initialize(Action onSuccess, Action<string> onError)
        {
            Debug.Log("ZK--> UGS before try");
            try
            {
                InitializationOptions options = new InitializationOptions().SetEnvironmentName(environment);

                await UnityServices.InitializeAsync(options);
                onSuccess();
                Debug.Log("ZK--> UGS init try success");
            }
            catch (Exception e)
            {
                // Debug.Log("UGS-> Failed : " + e.Message);
                Debug.Log("ZK--> UGS init fail " + e.Message);
                onError(e.Message);
            }
        }
    }
}
