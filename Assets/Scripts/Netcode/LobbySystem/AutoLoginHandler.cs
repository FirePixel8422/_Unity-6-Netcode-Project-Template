using System;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fire_Pixel.Networking
{
    public class AutoLoginHandler : MonoBehaviour
    {
        [SerializeField] private string mainSceneName = "Main Menu";


        private async void Awake()
        {
            InitializationOptions options = new InitializationOptions();
            string profile = $"Player{UnityEngine.Random.Range(0, int.MaxValue)}";
            options.SetProfile(profile);

            await UnityServices.InitializeAsync(options);

#if ENABLE_DEBUG_SYSTEMS
            AuthenticationService.Instance.SignOut();
#endif

            try
            {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }
            catch (Exception e)
            {
                DebugLogger.LogException(e);
            }

            //DebugLogger.Log("Logged into saved account!");
            //DebugLogger.Log("Player ID: " + AuthenticationService.Instance.PlayerId);

            SceneManager.LoadScene(mainSceneName);
        }
    }
}