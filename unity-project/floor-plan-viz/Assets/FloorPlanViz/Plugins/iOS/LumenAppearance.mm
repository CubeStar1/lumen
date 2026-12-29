#import <UIKit/UIKit.h>

extern "C" UIWindow* UnityGetMainWindow(void);

// The screen keeps the device's own look, whatever the app's window has been told to use.
extern "C" bool LumenSystemIsDark() {
    return UIScreen.mainScreen.traitCollection.userInterfaceStyle == UIUserInterfaceStyleDark;
}

// The numbers are those of AppearanceChoice, which are the same as UIUserInterfaceStyle's.
extern "C" void LumenUseAppearance(int choice) {
    UnityGetMainWindow().overrideUserInterfaceStyle = (UIUserInterfaceStyle)choice;
}
