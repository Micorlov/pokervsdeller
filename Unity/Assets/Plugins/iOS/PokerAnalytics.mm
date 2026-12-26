#import <FirebaseCore/FirebaseCore.h>
#import <FirebaseAnalytics/FirebaseAnalytics.h>
#import <StoreKit/StoreKit.h>

extern "C" char *DealerAnalyticsCountry() {
    __block NSString *country;
    void (^read)(void) = ^{ country = [SKPaymentQueue defaultQueue].storefront.countryCode; };
    if ([NSThread isMainThread]) read();
    else dispatch_sync(dispatch_get_main_queue(), read);
    return strdup((country ?: @"").UTF8String);
}

extern "C" void DealerAnalyticsEnable(int enabled) {
    dispatch_async(dispatch_get_main_queue(), ^{
        if (![FIRApp defaultApp]) {
            if (!enabled) return;
            [FIRApp configure];
        }
        [FIRAnalytics setConsent:@{
            FIRConsentTypeAnalyticsStorage: enabled ? FIRConsentStatusGranted : FIRConsentStatusDenied,
            FIRConsentTypeAdStorage: FIRConsentStatusDenied,
            FIRConsentTypeAdUserData: FIRConsentStatusDenied,
            FIRConsentTypeAdPersonalization: FIRConsentStatusDenied
        }];
        [FIRAnalytics setAnalyticsCollectionEnabled:enabled != 0];
        if (!enabled) [FIRAnalytics resetAnalyticsData];
    });
}

extern "C" void DealerAnalyticsLog(const char *event, const char *json) {
    NSString *name = [NSString stringWithUTF8String:event];
    NSData *data = [NSData dataWithBytes:json length:strlen(json)];
    NSDictionary *payload = [NSJSONSerialization JSONObjectWithData:data options:0 error:nil];
    NSMutableDictionary *params = [NSMutableDictionary dictionary];
    for (NSDictionary *p in payload[@"fields"])
        params[p[@"key"]] = [p[@"numeric"] boolValue] ? p[@"number"] : p[@"text"];
    dispatch_async(dispatch_get_main_queue(), ^{
        [FIRAnalytics logEventWithName:name parameters:params];
    });
}
