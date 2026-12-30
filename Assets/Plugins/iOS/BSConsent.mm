// Google's consent form (UMP) for Smash Festival (Scripts/BSConsent.cs), asked before the ads and before Meta's SDK. Its pod and the
// AdMob app's id in Info.plist come in with the phone's build (Editor/BSIosAds.cs) once that id is there; without them it only
// tells the phone's country. The answer is read from where the form keeps it (IAB TCF, in the user defaults).
#import <UIKit/UIKit.h>

// The bits of Scripts/BSConsent.cs.
enum { BSShowing = 1, BSFailed = 2, BSNotNeeded = 4, BSAnswered = 8, BSPersonal = 16, BSMeasure = 32 };

/// The countries where the law asks for a consent form (the EU, the UK and their neighbours), by the phone's region.
extern "C" bool BSConsentRegion(void)
{
    static NSString *all = @" AT BE BG HR CY CZ DK EE FI FR DE GR HU IE IT LV LT LU MT NL PL PT RO SK SI ES SE IS LI NO GB CH ";
    NSString *code = [NSLocale.currentLocale objectForKey:NSLocaleCountryCode];
    return code.length == 2 && [all containsString:[NSString stringWithFormat:@" %@ ", code]];
}

#if __has_include(<UserMessagingPlatform/UserMessagingPlatform.h>)
#import <UserMessagingPlatform/UserMessagingPlatform.h>

extern "C" UIViewController* UnityGetGLViewController(void);

static int bsState;
static BOOL bsAsked;

static int BSRead(void)
{
    UMPConsentStatus status = UMPConsentInformation.sharedInstance.consentStatus;
    if (status == UMPConsentStatusNotRequired) return BSNotNeeded;
    if (status == UMPConsentStatusRequired) return BSAnswered; // asked for, not given: a no
    if (status != UMPConsentStatusObtained) return BSFailed;
    NSString *yes = [NSUserDefaults.standardUserDefaults stringForKey:@"IABTCF_PurposeConsents"] ?: @"";
    BOOL (^purpose)(NSUInteger) = ^BOOL(NSUInteger n) { return yes.length >= n && [yes characterAtIndex:n - 1] == '1'; };
    int state = BSAnswered;
    if (purpose(1) && purpose(3) && purpose(4)) state |= BSPersonal; // stored on the phone, a profile made, ads chosen by it
    if (purpose(1) && purpose(7)) state |= BSMeasure;                // stored on the phone, how ads do is measured
    return state;
}

extern "C" void BSConsentAsk(void)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        if (bsAsked) return;
        bsAsked = YES;
        UMPRequestParameters *how = [UMPRequestParameters new];
#if TARGET_OS_SIMULATOR
        // Design/Araclar/izin_testi.sh: asked anew each time, with BS_EUROPE=1 as if the phone were in Europe.
        [UMPConsentInformation.sharedInstance reset];
        if ([NSProcessInfo.processInfo.environment[@"BS_EUROPE"] isEqualToString:@"1"]) {
            UMPDebugSettings *debug = [UMPDebugSettings new];
            debug.geography = UMPDebugGeographyEEA;
            how.debugSettings = debug;
        }
#endif
        [UMPConsentInformation.sharedInstance requestConsentInfoUpdateWithParameters:how completionHandler:^(NSError *error) {
            dispatch_async(dispatch_get_main_queue(), ^{
                // Offline: an answer from an earlier launch still counts.
                if (error) { NSLog(@"CONSENT not asked: %@", error.localizedDescription); bsState = BSRead(); return; }
                bsState = BSShowing;
                [UMPConsentForm loadAndPresentIfRequiredFromViewController:UnityGetGLViewController() completionHandler:^(NSError *formError) {
                    dispatch_async(dispatch_get_main_queue(), ^{
                        if (formError) NSLog(@"CONSENT no form: %@", formError.localizedDescription);
                        bsState = BSRead();
                    });
                }];
            });
        }];
    });
}

extern "C" int BSConsentState(void) { return bsState; }

extern "C" bool BSConsentChoices(void)
{
    return UMPConsentInformation.sharedInstance.privacyOptionsRequirementStatus == UMPPrivacyOptionsRequirementStatusRequired;
}

extern "C" void BSConsentAgain(void)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        [UMPConsentForm presentPrivacyOptionsFormFromViewController:UnityGetGLViewController() completionHandler:^(NSError *error) {
            dispatch_async(dispatch_get_main_queue(), ^{ bsState = BSRead(); });
        }];
    });
}

#else

extern "C" void BSConsentAsk(void) {}
extern "C" int BSConsentState(void) { return BSFailed; }
extern "C" bool BSConsentChoices(void) { return false; }
extern "C" void BSConsentAgain(void) {}

#endif
