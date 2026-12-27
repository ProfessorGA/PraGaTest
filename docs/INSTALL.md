# Install PraGa Test

Open [PraGa Test](https://praga-test.vercel.app) over HTTPS. Use **Install App** in the learner portal or Settings. Availability depends on the browser, device and any organization policy.

- Windows, macOS and desktop Chrome or Edge users can use the install icon or browser app menu. Choose Install and pin the shortcut as desired.
- On Android phones and tablets, open Chrome and choose Install app or Add to Home screen.
- On iPhone or iPad, use Safari, open Share, choose Add to Home Screen and confirm Add. Enable Open as Web App if offered. Launch from the new icon.
- On macOS Safari, use Add to Dock where available. If installation is unavailable, use the site directly.

Open the shortcut, sign in and verify your profile. Select a time zone under Preferences. Push is optional. Use the notification control to enable or remove the subscription. The app requests permission only after a user action. On shared devices disable push and sign out before leaving.

The service worker stores icons and an offline study prompt. Authentication, API responses, administration and assessment answers stay out of its cache. Reconnect to resume. When an update appears, save drafts and refresh. Uninstall through device or browser settings. Uninstalling does not delete your account.

## Native projects for developers

Mobile contains Capacitor Android and iOS projects configured for the canonical HTTPS app. From Mobile use Node 22 or a compatible newer runtime and run the following.

```sh
npm ci
npx cap sync
npx cap open android
# On a Mac with Xcode
npx cap open ios
```

Use Android Studio with its matching SDK and JDK or Xcode on macOS with an Apple signing team. Configure a unique application identifier and private signing keys before distribution. This development shell depends on network access to the hosted site. Review the remote origin, package local assets and configure API origins and cookies before store distribution. Verify deep links, downloads, session persistence, device safe areas and push on real devices. Native push would need a separate platform integration. No native binary is signed or published.
