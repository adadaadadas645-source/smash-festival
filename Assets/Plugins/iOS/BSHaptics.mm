#import <UIKit/UIKit.h>

// The phone's fine taps: 0 a light tick, 1 a hard knock.
extern "C" void BSHapticTap(int kind)
{
    static UIImpactFeedbackGenerator *light, *hard;
    if (light == nil)
    {
        light = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleLight];
        hard = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleHeavy];
    }
    UIImpactFeedbackGenerator *g = kind == 0 ? light : hard;
    [g impactOccurred];
    [light prepare];
    [hard prepare];
}

// A blow as strong as what was struck: 0 barely felt, 1 the hardest.
static UIImpactFeedbackGenerator *soft, *medium, *heavy;

// The engine starts with the app: started by the first blow, it held that frame up.
extern "C" void BSHapticWarm()
{
    if (soft != nil) return;
    soft = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleLight];
    medium = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleMedium];
    heavy = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleHeavy];
    [soft prepare];
    [medium prepare];
    [heavy prepare];
}

extern "C" void BSHapticKnock(float strength)
{
    BSHapticWarm();
    UIImpactFeedbackGenerator *g = strength < 0.45f ? soft : strength < 0.8f ? medium : heavy;
    [g impactOccurredWithIntensity:fmin(1.0, fmax(0.2, strength < 0.45f ? strength * 2.0 : strength < 0.8f ? strength * 1.25 : strength))];
    [g prepare];
}
