// Planet Resort device bridge. Called from Assets/PlanetResort/Game/App/DeviceInfo.cs via [DllImport("__Internal")].
// Unity runs scripts on the UIKit main thread on iOS, so UIKit can be read directly.
#import <UIKit/UIKit.h>

// Body text size, in points, that iOS uses for each Dynamic Type setting ("Large" is the default, 17 pt).
static float PRBodyPoints(UIContentSizeCategory c)
{
    if ([c isEqualToString:UIContentSizeCategoryExtraSmall]) return 14.0f;
    if ([c isEqualToString:UIContentSizeCategorySmall]) return 15.0f;
    if ([c isEqualToString:UIContentSizeCategoryMedium]) return 16.0f;
    if ([c isEqualToString:UIContentSizeCategoryLarge]) return 17.0f;
    if ([c isEqualToString:UIContentSizeCategoryExtraLarge]) return 19.0f;
    if ([c isEqualToString:UIContentSizeCategoryExtraExtraLarge]) return 21.0f;
    if ([c isEqualToString:UIContentSizeCategoryExtraExtraExtraLarge]) return 23.0f;
    if ([c isEqualToString:UIContentSizeCategoryAccessibilityMedium]) return 28.0f;
    if ([c isEqualToString:UIContentSizeCategoryAccessibilityLarge]) return 33.0f;
    if ([c isEqualToString:UIContentSizeCategoryAccessibilityExtraLarge]) return 40.0f;
    if ([c isEqualToString:UIContentSizeCategoryAccessibilityExtraExtraLarge]) return 47.0f;
    if ([c isEqualToString:UIContentSizeCategoryAccessibilityExtraExtraExtraLarge]) return 53.0f;
    return 17.0f;
}

extern "C" {

// 1 when Low Power Mode is on (Settings, Battery).
int _PRLowPowerMode(void)
{
    return [[NSProcessInfo processInfo] isLowPowerModeEnabled] ? 1 : 0;
}

// The player's Dynamic Type setting as a multiple of the default size (1 = "Large").
float _PRTextScale(void)
{
    UIContentSizeCategory c = [UIApplication sharedApplication].preferredContentSizeCategory;
    return PRBodyPoints(c) / 17.0f;
}

}
