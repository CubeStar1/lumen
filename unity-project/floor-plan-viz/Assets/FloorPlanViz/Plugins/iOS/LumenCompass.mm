#import <CoreLocation/CoreLocation.h>
#import <UIKit/UIKit.h>

extern "C" UIViewController* UnityGetGLViewController(void);

/// Reads the magnetic heading, which unlike a location needs no permission.
@interface LumenCompass : NSObject <CLLocationManagerDelegate>
@property(nonatomic, strong) CLLocationManager* manager;
@property(nonatomic) double heading;
@property(nonatomic) double accuracy;
@end

@implementation LumenCompass

- (instancetype)init {
    if (self = [super init]) {
        _accuracy = -1;
        _manager = [CLLocationManager new];
        _manager.delegate = self;
        _manager.headingFilter = kCLHeadingFilterNone;
    }
    return self;
}

- (void)locationManager:(CLLocationManager*)manager didUpdateHeading:(CLHeading*)heading {
    self.heading = heading.magneticHeading;
    self.accuracy = heading.headingAccuracy;
}

- (BOOL)locationManagerShouldDisplayHeadingCalibration:(CLLocationManager*)manager {
    return YES;
}

/// Headings are given for the edge of the device that is up on the screen.
- (void)followInterface {
    switch (UnityGetGLViewController().view.window.windowScene.interfaceOrientation) {
        case UIInterfaceOrientationLandscapeLeft:
            self.manager.headingOrientation = CLDeviceOrientationLandscapeRight;
            break;
        case UIInterfaceOrientationLandscapeRight:
            self.manager.headingOrientation = CLDeviceOrientationLandscapeLeft;
            break;
        case UIInterfaceOrientationPortraitUpsideDown:
            self.manager.headingOrientation = CLDeviceOrientationPortraitUpsideDown;
            break;
        default:
            self.manager.headingOrientation = CLDeviceOrientationPortrait;
    }
}

@end

static LumenCompass* compass;

extern "C" {

bool LumenCompassAvailable(void) { return [CLLocationManager headingAvailable]; }

void LumenCompassStart(void) {
    if (compass == nil)
        compass = [LumenCompass new];
    compass.accuracy = -1;
    [compass followInterface];
    [compass.manager startUpdatingHeading];
}

void LumenCompassStop(void) { [compass.manager stopUpdatingHeading]; }

/// The accuracy is in degrees either way, and negative while there is no usable reading.
void LumenCompassRead(float* heading, float* accuracy) {
    [compass followInterface];
    *heading = (float)compass.heading;
    *accuracy = compass == nil ? -1 : (float)compass.accuracy;
}

}
