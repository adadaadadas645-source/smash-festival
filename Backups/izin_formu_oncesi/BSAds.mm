// Unity LevelPlay for Smash Festival (Scripts/BSAdNetwork.cs): any number of ad units, each loaded, asked and shown by its id.
// Everything runs on the main thread and is told back as (event, unit, detail): "started", "loaded", "failed", "shown", "reward",
// "closed", "notshown". The pods come in with the phone's build (Editor/BSIosAds.cs); the simulator's build has none, and no ads.
#import <UIKit/UIKit.h>

typedef void (*BSAdsTold)(const char *ev, const char *unit, const char *detail);

#if TARGET_OS_SIMULATOR

extern "C" void BSAdsInit(BSAdsTold told, const char *appKey) {}
extern "C" void BSAdsLoad(const char *unit, bool interstitial) {}
extern "C" bool BSAdsReady(const char *unit) { return false; }
extern "C" void BSAdsShow(const char *unit, bool interstitial) {}

#else

#import <IronSource/IronSource.h>
#import <AppTrackingTransparency/AppTrackingTransparency.h>

extern "C" UIViewController* UnityGetGLViewController(void);

static BSAdsTold bsTold;
static NSMutableDictionary<NSString *, id> *bsAds;
static NSString *bsKey;
static int bsTries;

static void BSTell(NSString *ev, NSString *unit, NSString *detail)
{
    if (bsTold) bsTold(ev.UTF8String, (unit ?: @"").UTF8String, (detail ?: @"").UTF8String);
}

static NSString *BSWhy(NSError *e) { return e ? [NSString stringWithFormat:@"%ld %@", (long)e.code, e.localizedDescription ?: @""] : @""; }

@interface BSAdsEar : NSObject <LPMInterstitialAdDelegate, LPMRewardedAdDelegate>
@end

@implementation BSAdsEar
- (void)didLoadAdWithAdInfo:(LPMAdInfo *)info { BSTell(@"loaded", info.adUnitId, info.adNetwork); }
- (void)didFailToLoadAdWithAdUnitId:(NSString *)unit error:(NSError *)error { BSTell(@"failed", unit, BSWhy(error)); }
- (void)didDisplayAdWithAdInfo:(LPMAdInfo *)info { BSTell(@"shown", info.adUnitId, @""); }
- (void)didFailToDisplayAdWithAdInfo:(LPMAdInfo *)info error:(NSError *)error { BSTell(@"notshown", info.adUnitId, BSWhy(error)); }
- (void)didClickAdWithAdInfo:(LPMAdInfo *)info {}
- (void)didCloseAdWithAdInfo:(LPMAdInfo *)info { BSTell(@"closed", info.adUnitId, @""); }
- (void)didRewardAdWithAdInfo:(LPMAdInfo *)info reward:(LPMReward *)reward { BSTell(@"reward", info.adUnitId, @""); }
@end

static BSAdsEar *bsEar;

/// Where the law asks for a consent form (the EU, the UK and their neighbours) and there is none yet, ads are not made personal.
static BOOL BSAsksConsent(void)
{
    static NSString *all = @" AT BE BG HR CY CZ DK EE FI FR DE GR HU IE IT LV LT LU MT NL PL PT RO SK SI ES SE IS LI NO GB CH ";
    NSString *code = [NSLocale.currentLocale objectForKey:NSLocaleCountryCode];
    return code.length == 2 && [all containsString:[NSString stringWithFormat:@" %@ ", code]];
}

static void BSStart(void)
{
    if (BSAsksConsent()) [LPMPrivacySettings setGDPRConsent:NO];
    LPMInitRequestBuilder *request = [[LPMInitRequestBuilder alloc] initWithAppKey:bsKey];
    [LevelPlay initWithRequest:[request build] completion:^(LPMConfiguration *config, NSError *error) {
        dispatch_async(dispatch_get_main_queue(), ^{
            if (!error) { BSTell(@"started", @"", @""); return; }
            BSTell(@"nostart", @"", BSWhy(error));
            // Offline at the start, perhaps: tried again, a few times.
            if (++bsTries < 6) dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(30 * bsTries * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{ BSStart(); });
        });
    }];
}

extern "C" void BSAdsInit(BSAdsTold told, const char *appKey)
{
    bsTold = told;
    bsKey = [NSString stringWithUTF8String:appKey ?: ""];
    dispatch_async(dispatch_get_main_queue(), ^{
        if (bsEar) return;
        bsEar = [BSAdsEar new];
        bsAds = [NSMutableDictionary new];
        // Apple's tracking question, asked once; whatever the answer, ads start.
        if (ATTrackingManager.trackingAuthorizationStatus != ATTrackingManagerAuthorizationStatusNotDetermined) { BSStart(); return; }
        [ATTrackingManager requestTrackingAuthorizationWithCompletionHandler:^(ATTrackingManagerAuthorizationStatus status) {
            dispatch_async(dispatch_get_main_queue(), ^{ BSStart(); });
        }];
    });
}

extern "C" void BSAdsLoad(const char *unit, bool interstitial)
{
    NSString *u = [NSString stringWithUTF8String:unit];
    dispatch_async(dispatch_get_main_queue(), ^{
        id ad = bsAds[u];
        if (!ad) {
            if (interstitial) { LPMInterstitialAd *i = [[LPMInterstitialAd alloc] initWithAdUnitId:u]; [i setDelegate:bsEar]; ad = i; }
            else { LPMRewardedAd *r = [[LPMRewardedAd alloc] initWithAdUnitId:u]; [r setDelegate:bsEar]; ad = r; }
            bsAds[u] = ad;
        }
        if (interstitial) [(LPMInterstitialAd *)ad loadAd]; else [(LPMRewardedAd *)ad loadAd];
    });
}

extern "C" bool BSAdsReady(const char *unit)
{
    id ad = bsAds[[NSString stringWithUTF8String:unit]];
    if ([ad isKindOfClass:LPMInterstitialAd.class]) return [(LPMInterstitialAd *)ad isAdReady];
    if ([ad isKindOfClass:LPMRewardedAd.class]) return [(LPMRewardedAd *)ad isAdReady];
    return false;
}

extern "C" void BSAdsShow(const char *unit, bool interstitial)
{
    NSString *u = [NSString stringWithUTF8String:unit];
    dispatch_async(dispatch_get_main_queue(), ^{
        if (interstitial) [(LPMInterstitialAd *)bsAds[u] showAdWithViewController:UnityGetGLViewController() placementName:nil];
        else [(LPMRewardedAd *)bsAds[u] showAdWithViewController:UnityGetGLViewController() placementName:nil];
    });
}

#endif
