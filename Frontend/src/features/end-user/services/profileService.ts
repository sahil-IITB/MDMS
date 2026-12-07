import backendApi, { getBackendCsrfToken } from "../../../services/backendApi";
import type { NotificationPreferences, UserProfile } from "../types/profile";

const PROFILE_URL = "/end-user/profile";

export function getCurrentUserProfile() {
    return backendApi.get<UserProfile>(PROFILE_URL);
}

export async function updateCurrentUserProfile(updates: Pick<UserProfile, "name" | "phone">) {
    const token = await getBackendCsrfToken();
    return backendApi.put<UserProfile>(PROFILE_URL, updates, {
        headers: { "X-XSRF-TOKEN": token },
    });
}

export async function updateNotificationPreferences(preferences: NotificationPreferences) {
    const token = await getBackendCsrfToken();
    return backendApi.put<UserProfile>(`${PROFILE_URL}/notification-preferences`, preferences, {
        headers: { "X-XSRF-TOKEN": token },
    });
}

export async function changeCurrentPassword(currentPassword: string, newPassword: string) {
    const token = await getBackendCsrfToken();
    await backendApi.put(`${PROFILE_URL}/password`, { currentPassword, newPassword }, {
        headers: { "X-XSRF-TOKEN": token },
    });
}
