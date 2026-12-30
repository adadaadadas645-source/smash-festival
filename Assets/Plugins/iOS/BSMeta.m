// Meta's SDK for Smash Festival (Scripts/BSMeta.cs), to measure our own ads. Plain Objective-C, not .mm: the SDK's Swift header
// needs modules, which Objective-C++ does not have here. The pods and Info.plist's keys come in with the phone's build
// (Editor/BSIosAds.cs); the simulator's build has none.
#import <UIKit/UIKit.h>

#if TARGET_OS_SIMULATOR

void BSMetaStart(const char *appId, const char *clientToken) {}
void BSMetaStop(void) {}
void BSMetaLevel(const char *level) {}
void BSMetaPurchase(double price, const char *currency, const char *product) {}

#else

#import <AppTrackingTransparency/AppTrackingTransparency.h>
// The SDK's Swift header names these three's types but calls them in only where modules are on: not in Unity's project.
#import <AuthenticationServices/AuthenticationServices.h>
#import <SafariServices/SafariServices.h>
#import <StoreKit/StoreKit.h>
#import <FBSDKCoreKit/FBSDKCoreKit.h>
#import <FBSDKCoreKit/FBSDKCoreKit-Swift.h>

static BOOL bsMetaAsked, bsMetaOn;
static NSMutableArray<dispatch_block_t> *bsMetaWaiting; // what happened before the SDK was up
static id bsMetaOpened;
static int bsMetaTurn; // a start that was stopped meanwhile does not go on

static void BSMetaTell(dispatch_block_t what)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        if (bsMetaOn) what();
        else if (bsMetaWaiting) [bsMetaWaiting addObject:what];
    });
}

/// Starts after the ads have asked Apple's tracking question, so that a yes counts from the install on. The question may never
/// come (no ads, no server): after a minute it starts without.
static void BSMetaTry(int seconds, int turn)
{
    if (turn != bsMetaTurn) return;
    BOOL open = ATTrackingManager.trackingAuthorizationStatus == ATTrackingManagerAuthorizationStatusNotDetermined;
    if (open && seconds < 60)
    {
        dispatch_after(dispatch_time(DISPATCH_TIME_NOW, NSEC_PER_SEC), dispatch_get_main_queue(), ^{ BSMetaTry(seconds + 1, turn); });
        return;
    }
    [FBSDKApplicationDelegate.sharedInstance initializeSDK];
    [FBSDKAppEvents.shared activateApp]; // the install, once, and this opening
    bsMetaOpened = [NSNotificationCenter.defaultCenter addObserverForName:UIApplicationDidBecomeActiveNotification object:nil queue:NSOperationQueue.mainQueue
                                                usingBlock:^(NSNotification *n) { [FBSDKAppEvents.shared activateApp]; }];
    bsMetaOn = YES;
    for (dispatch_block_t what in bsMetaWaiting) what();
    bsMetaWaiting = nil;
}

void BSMetaStart(const char *appId, const char *clientToken)
{
    // The two ids are read by the SDK from Info.plist.
    dispatch_async(dispatch_get_main_queue(), ^{
        if (bsMetaAsked) return;
        bsMetaAsked = YES;
        bsMetaWaiting = [NSMutableArray new];
        BSMetaTry(0, ++bsMetaTurn);
    });
}

/// The player's yes is gone (Scripts/BSConsent.cs).
void BSMetaStop(void)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        bsMetaTurn++;
        bsMetaAsked = bsMetaOn = NO;
        bsMetaWaiting = nil;
        if (bsMetaOpened) [NSNotificationCenter.defaultCenter removeObserver:bsMetaOpened];
        bsMetaOpened = nil;
    });
}

void BSMetaLevel(const char *level)
{
    NSString *l = [NSString stringWithUTF8String:level ?: ""];
    BSMetaTell(^{ [FBSDKAppEvents.shared logEvent:FBSDKAppEventNameAchievedLevel parameters:@{ FBSDKAppEventParameterNameLevel: l }]; });
}

void BSMetaPurchase(double price, const char *currency, const char *product)
{
    NSString *c = [NSString stringWithUTF8String:currency ?: ""], *p = [NSString stringWithUTF8String:product ?: ""];
    BSMetaTell(^{
        [FBSDKAppEvents.shared logPurchase:price currency:c parameters:@{ FBSDKAppEventParameterNameContentID: p, FBSDKAppEventParameterNameContentType: @"product" }];
    });
}

#endif
