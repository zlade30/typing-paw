// The iPhone side of Assets/Scripts/InstallTracking.cs: Apple's "Allow tracking?" prompt,
// and starting Meta's and TikTok's SDKs (Swift packages from
// Assets/Editor/InstallTrackingDependencies.xml). Plain C functions, called from C#.

import Foundation
import AppTrackingTransparency
import FBSDKCoreKit
import TikTokBusinessSDK

/// Apple's answer so far: 0 not asked yet, 1 restricted, 2 denied, 3 allowed.
@_cdecl("PawTrackingAttStatus")
public func PawTrackingAttStatus() -> Int32 {
    return Int32(ATTrackingManager.trackingAuthorizationStatus.rawValue)
}

public typealias PawAttAnswer = @convention(c) (Int32) -> Void

/// Shows Apple's prompt (only if it was never answered) and passes on the answer.
@_cdecl("PawTrackingRequestAtt")
public func PawTrackingRequestAtt(_ done: PawAttAnswer) {
    DispatchQueue.main.async {
        ATTrackingManager.requestTrackingAuthorization { status in
            done(Int32(status.rawValue))
        }
    }
}

/// Meta: the app id and client token are in Info.plist, with its logging switched off
/// (Assets/Editor/InstallTrackingBuild.cs). Turning it on and starting the SDK logs the
/// install. Meta reads Apple's answer itself.
@_cdecl("PawTrackingStartMeta")
public func PawTrackingStartMeta() {
    DispatchQueue.main.async {
        Settings.shared.isAutoLogAppEventsEnabled = true
        Settings.shared.isAdvertiserIDCollectionEnabled = true
        ApplicationDelegate.shared.initializeSDK()
        AppEvents.shared.activateApp()
        NSLog("[PawType] Install tracking: Meta started")
    }
}

/// TikTok: logs installs, launches and retention on its own once started.
@_cdecl("PawTrackingStartTikTok")
public func PawTrackingStartTikTok(_ secret: UnsafePointer<CChar>, _ appId: UnsafePointer<CChar>,
                                   _ tikTokAppId: UnsafePointer<CChar>, _ debug: Int32) {
    let s = String(cString: secret), a = String(cString: appId), t = String(cString: tikTokAppId)
    DispatchQueue.main.async {
        guard let config = TikTokConfig(accessToken: s, appId: a, tiktokAppId: t) else {
            NSLog("[PawType] Install tracking: TikTok config refused")
            return
        }
        if debug != 0 { config.enableDebugMode() }
        TikTokBusiness.initializeSdk(config) { success, error in
            NSLog("[PawType] Install tracking: TikTok started: \(success)\(debug != 0 ? " (debug mode)" : "")"
                  + (error.map { " \($0.localizedDescription)" } ?? ""))
        }
    }
}
