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
