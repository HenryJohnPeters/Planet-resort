// Planet Resort: native share sheet for postcards.
// Called from Assets/PlanetResort/Game/UI/Shell/Sharing.cs through [DllImport("__Internal")].

#import <UIKit/UIKit.h>

// Provided by the Unity-generated Xcode project.
extern UIViewController* UnityGetGLViewController();

extern "C" void PRShare_Image(const char* path, const char* text)
{
    NSString* filePath = path ? [NSString stringWithUTF8String:path] : nil;
    NSString* message = text ? [NSString stringWithUTF8String:text] : nil;

    dispatch_async(dispatch_get_main_queue(), ^{
        NSMutableArray* items = [NSMutableArray array];
        if (message.length > 0) [items addObject:message];
        if (filePath.length > 0 && [[NSFileManager defaultManager] fileExistsAtPath:filePath])
            [items addObject:[NSURL fileURLWithPath:filePath]];
        if (items.count == 0) return;

        UIViewController* root = UnityGetGLViewController();
        if (root == nil || root.view == nil) return;

        UIActivityViewController* sheet = [[UIActivityViewController alloc] initWithActivityItems:items applicationActivities:nil];

        // "Save Image" terminates the app unless Info.plist explains why it wants to add to the photo
        // library, so only offer it when that explanation is present.
        if ([[NSBundle mainBundle] objectForInfoDictionaryKey:@"NSPhotoLibraryAddUsageDescription"] == nil)
            sheet.excludedActivityTypes = @[UIActivityTypeSaveToCameraRoll];

        // iPad presents the sheet as a popover, which must be anchored or UIKit throws.
        UIPopoverPresentationController* popover = sheet.popoverPresentationController;
        if (popover != nil)
        {
            popover.sourceView = root.view;
            popover.sourceRect = CGRectMake(CGRectGetMidX(root.view.bounds), CGRectGetMidY(root.view.bounds), 1.0, 1.0);
            popover.permittedArrowDirections = 0;
        }

        // Present from the top-most controller in case something is already on screen.
        UIViewController* presenter = root;
        while (presenter.presentedViewController != nil && !presenter.presentedViewController.isBeingDismissed)
            presenter = presenter.presentedViewController;
        [presenter presentViewController:sheet animated:YES completion:nil];
    });
}
