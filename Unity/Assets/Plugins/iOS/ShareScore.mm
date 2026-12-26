#import <UIKit/UIKit.h>
extern "C" UIViewController *UnityGetGLViewController(void);

extern "C" int DealerShareScore(const char *text, const void *png, int length) {
    NSString *score = [NSString stringWithUTF8String:text];
    UIImage *card = length ? [UIImage imageWithData:[NSData dataWithBytes:png length:length]] : nil;
    if ((length && !card) || !score) return 0;
    NSArray *items = card ? @[card, score] : @[score];
    __block int opened = 0;
    void (^present)(void) = ^{
        UIViewController *host = UnityGetGLViewController();
        if (!host.view.window || host.presentedViewController) return;
        UIActivityViewController *sheet = [[UIActivityViewController alloc]
            initWithActivityItems:items applicationActivities:nil];
        sheet.popoverPresentationController.sourceView = host.view;
        CGRect bounds = host.view.bounds;
        sheet.popoverPresentationController.sourceRect = CGRectMake(CGRectGetMidX(bounds), CGRectGetMaxY(bounds)*.87, 1, 1);
        [host presentViewController:sheet animated:YES completion:nil];
        opened = 1;
    };
    if ([NSThread isMainThread]) present();
    else dispatch_sync(dispatch_get_main_queue(), present);
    return opened;
}
