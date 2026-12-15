// Planet Resort haptics bridge. Called from Assets/PlanetResort/Game/Audio/Haptics.cs via [DllImport("__Internal")].
// Uses the UIKit feedback generators (Taptic Engine); on devices without one the calls are harmless no-ops.
#import <UIKit/UIKit.h>

static UIImpactFeedbackGenerator *PRImpact[3];
static UINotificationFeedbackGenerator *PRNotification;
static UISelectionFeedbackGenerator *PRSelection;

static void PRRunOnMain(void (^block)(void))
{
    if ([NSThread isMainThread]) block();
    else dispatch_async(dispatch_get_main_queue(), block);
}

extern "C" {

// style: 0 light, 1 medium, 2 heavy
void _PRHapticsImpact(int style)
{
    if (style < 0) style = 0;
    if (style > 2) style = 2;
    PRRunOnMain(^{
        if (PRImpact[style] == nil) {
            UIImpactFeedbackStyle s = style == 0 ? UIImpactFeedbackStyleLight
                                    : (style == 1 ? UIImpactFeedbackStyleMedium : UIImpactFeedbackStyleHeavy);
            PRImpact[style] = [[UIImpactFeedbackGenerator alloc] initWithStyle:s];
        }
        [PRImpact[style] impactOccurred];
        [PRImpact[style] prepare];      // keep the Taptic Engine warm for the next tap
    });
}

// type: 0 success, 1 warning, 2 error
void _PRHapticsNotification(int type)
{
    PRRunOnMain(^{
        if (PRNotification == nil) PRNotification = [[UINotificationFeedbackGenerator alloc] init];
        UINotificationFeedbackType t = type == 0 ? UINotificationFeedbackTypeSuccess
                                     : (type == 1 ? UINotificationFeedbackTypeWarning : UINotificationFeedbackTypeError);
        [PRNotification notificationOccurred:t];
        [PRNotification prepare];
    });
}

void _PRHapticsSelection(void)
{
    PRRunOnMain(^{
        if (PRSelection == nil) PRSelection = [[UISelectionFeedbackGenerator alloc] init];
        [PRSelection selectionChanged];
        [PRSelection prepare];
    });
}

}
