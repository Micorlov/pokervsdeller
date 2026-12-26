#import <Foundation/Foundation.h>
#import <UserNotifications/UserNotifications.h>
#include <atomic>

static NSString *const enabledKey = @"dealer.invites.enabled";
static NSString *const giftID = @"dealer.evening";
static std::atomic<int> state(0); // off, on, waiting, denied
static NSArray<NSString *> *identifiers() {
    NSMutableArray *ids = [NSMutableArray array];
    for (int i=1;i<=7;i++) [ids addObject:[giftID stringByAppendingFormat:@".%d",i]];
    return ids;
}
static void disableInvites(int result) {
    [NSUserDefaults.standardUserDefaults setBool:NO forKey:enabledKey];
    auto center = UNUserNotificationCenter.currentNotificationCenter;
    [center removePendingNotificationRequestsWithIdentifiers:identifiers()];
    [center removeDeliveredNotificationsWithIdentifiers:identifiers()];
    state = result;
}
extern "C" int DealerInviteStatus() { return state.load(); }
extern "C" void DealerClearInvites() {
    [UNUserNotificationCenter.currentNotificationCenter removeDeliveredNotificationsWithIdentifiers:identifiers()];
}
extern "C" void DealerInvites(int mode,int chips,bool hebrew) {
    if (mode == 0) { disableInvites(0); return; }
    if (state == 2) return;
    if (mode < 0 && ![NSUserDefaults.standardUserDefaults boolForKey:enabledKey]) return;
    state = 2;
    auto center = UNUserNotificationCenter.currentNotificationCenter;
    [center requestAuthorizationWithOptions:UNAuthorizationOptionAlert | UNAuthorizationOptionSound
                        completionHandler:^(BOOL granted,NSError *error) {
        if (!granted || error) { disableInvites(3); return; }
        NSArray *bodies = hebrew ? @[
            @"שמרתי לך מקום ליד השולחן. מתנה של %d צ׳יפים מחכה לך. בא לך לשחק?",
            @"ערב טוב! הכנתי לך %d צ׳יפים. נפגש בשולחן?",
            @"הקלפים מוכנים ויש לך %d צ׳יפים במתנה. מתאים לך סיבוב?"
        ] : @[
            @"I saved you a seat. Your %d chips are ready. Fancy a game?",
            @"Good evening! I have %d chips for you. Meet me at the table?",
            @"Cards are shuffled. Join me for a hand? Your %d chips are ready."
        ];
        NSArray *ids = identifiers();
        dispatch_group_t group = dispatch_group_create();
        __block BOOL failed = NO;
        for (int i=0;i<7;i++) {
            UNMutableNotificationContent *content = [UNMutableNotificationContent new];
            content.title = hebrew ? @"הדילרית שלך" : @"Your dealer";
            content.body = [NSString stringWithFormat:bodies[i%3],chips];
            content.sound = UNNotificationSound.defaultSound;
            content.threadIdentifier = giftID;
            NSDateComponents *when = [NSDateComponents new];
            when.weekday = i+1;
            when.hour = 20;
            when.minute = 0;
            auto trigger = [UNCalendarNotificationTrigger triggerWithDateMatchingComponents:when repeats:YES];
            auto request = [UNNotificationRequest requestWithIdentifier:ids[i] content:content trigger:trigger];
            dispatch_group_enter(group);
            [center addNotificationRequest:request withCompletionHandler:^(NSError *err) {
                dispatch_async(dispatch_get_main_queue(), ^{
                    if (err) failed = YES;
                    dispatch_group_leave(group);
                });
            }];
        }
        dispatch_group_notify(group,dispatch_get_main_queue(), ^{
            if (failed) disableInvites(3);
            else {
                [NSUserDefaults.standardUserDefaults setBool:YES forKey:enabledKey];
                state = 1;
            }
        });
    }];
}
