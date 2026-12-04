using System;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.Experimental;

namespace Showdown.UI
{
    /// <summary>First launch only: nothing of the game is built until ACCEPT is tapped.</summary>
    public sealed class AcceptScreen : VisualElement
    {
        // No separate terms page exists: both links open the privacy policy named on the Play listing.
        public const string PrivacyUrl = "https://micorlov.github.io/poker-vs-dealer/privacy-policy.html";

        public AcceptScreen(Action accept)
        {
            this.AbsFill().Center().Pad(Theme.Spacing.Lg);

            Add(Ui.Title("READY TO PLAY?"));

            var body = Ui.Body("By tapping ACCEPT, you agree to our <link=\"terms\"><u>Terms of Service</u></link> "
                + "and acknowledge that our <link=\"privacy\"><u>Privacy Policy</u></link> applies.");
            body.style.whiteSpace = WhiteSpace.Normal;
            body.style.unityTextAlign = TextAnchor.MiddleCenter;
            body.style.marginTop = Theme.Spacing.Lg;
            body.style.marginBottom = Theme.Spacing.Lg;
            body.RegisterCallback<PointerUpLinkTagEvent>(_ => Application.OpenURL(PrivacyUrl));
            Add(body);

            var button = new PubButton("ACCEPT", accept);
            button.style.alignSelf = Align.Stretch;
            Add(button);
        }
    }
}
