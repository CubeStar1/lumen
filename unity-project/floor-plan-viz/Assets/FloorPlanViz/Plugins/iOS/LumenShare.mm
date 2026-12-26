#import <UIKit/UIKit.h>

extern "C" UIViewController* UnityGetGLViewController(void);

extern "C" void LumenShareFile(const char* path) {
    NSURL* file = [NSURL fileURLWithPath:[NSString stringWithUTF8String:path]];
    UIViewController* host = UnityGetGLViewController();
    UIActivityViewController* sheet = [[UIActivityViewController alloc] initWithActivityItems:@[ file ] applicationActivities:nil];

    // An iPad shows the sheet as a popover, which has to come from somewhere.
    CGRect bounds = host.view.bounds;
    sheet.popoverPresentationController.sourceView = host.view;
    sheet.popoverPresentationController.sourceRect = CGRectMake(CGRectGetMidX(bounds), CGRectGetMaxY(bounds) - 120, 1, 1);
    sheet.popoverPresentationController.permittedArrowDirections = UIPopoverArrowDirectionDown;
    [host presentViewController:sheet animated:YES completion:nil];
}
