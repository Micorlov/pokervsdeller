using System;
using System.Collections;
using Orlov.CrossPromo;
using Showdown.Game;
using Showdown.Qa;
using Showdown.UI;
using UnityEngine;

namespace Showdown
{
    /// <summary>
    /// The one object in the scene. It stands up the UI host, then the game layer, then the app shell.
    /// </summary>
    public sealed class ShowdownApp : MonoBehaviour
    {
        private AppRoot root;

        private void Awake()
        {
            gameObject.AddComponent<UiHost>();
            if (QaCapture.Requested) gameObject.AddComponent<QaCapture>();
        }

        private void Start()
        {
            GameBootstrap.Create(UiHost.Instance);
            Bj21Promo.Init("pokervsdealer");

            var storage = new PlayerPrefsStore();
            // QA captures drive the screens unattended, so they skip the first-launch question.
            if (TermsStore.IsAccepted(storage) || QaScenarios.Requested != null || QaCapture.Requested)
            {
                OpenApp();
                return;
            }

            AcceptScreen gate = null;
            Action<float> back = _ =>
            {
                if (Input.GetKeyDown(KeyCode.Escape)) Application.Quit();
            };
            gate = new AcceptScreen(() =>
            {
                TermsStore.Accept(storage);
                UiHost.Frame -= back;
                gate.RemoveFromHierarchy();
                OpenApp();
            });
            UiHost.Frame += back;
            UiHost.Instance.SafeRoot.Add(gate);
        }

        private void OpenApp()
        {
            root = new AppRoot(UiHost.Instance.SafeRoot);
            AppServices.Navigator = root;

            string scenario = QaScenarios.Requested;
            if (scenario != null) StartCoroutine(QaScenarios.Run(scenario));
            else if (!QaCapture.Requested) StartCoroutine(AutoPromo());
        }

        /// <summary>
        /// One try per launch, 2 s after Home is up. This build shows no ads, so the only guards are: still on a
        /// loaded Home and no question dialog open.
        /// </summary>
        private IEnumerator AutoPromo()
        {
            yield return new WaitForSecondsRealtime(2f);
            Bj21Promo.TryAutoShow(() => root.Current == ScreenName.Home && AppServices.Table.BankrollLoaded
                                        && ConfirmDialog.Open == null);
        }
    }
}
