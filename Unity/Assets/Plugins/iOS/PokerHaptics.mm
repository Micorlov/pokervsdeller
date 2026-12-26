#import <UIKit/UIKit.h>

extern "C" void DealerHaptic(int win) {
    dispatch_async(dispatch_get_main_queue(), ^{
        if (win) {
            static UINotificationFeedbackGenerator *success = [UINotificationFeedbackGenerator new];
            [success notificationOccurred:UINotificationFeedbackTypeSuccess];
        } else {
            static UIImpactFeedbackGenerator *tap = [[UIImpactFeedbackGenerator alloc]
                initWithStyle:UIImpactFeedbackStyleLight];
            [tap impactOccurred];
        }
    });
}
