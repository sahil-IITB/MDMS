import API from "../../../services/http";
import type { NotificationPreferences, UserProfile } from "../types/profile";

const END_USER_ID = "2";

export function getCurrentUserProfile() {
    return API.get<UserProfile>(`/users/${END_USER_ID}`);
}

export function updateCurrentUserProfile(
    updates: Pick<UserProfile, "name" | "email" | "phone">,
) {
    return API.patch<UserProfile>(`/users/${END_USER_ID}`, updates);
}

export function updateNotificationPreferences(
    notificationPreferences: NotificationPreferences,
) {
    return API.patch<UserProfile>(`/users/${END_USER_ID}`, {
        notificationPreferences,
    });
}
