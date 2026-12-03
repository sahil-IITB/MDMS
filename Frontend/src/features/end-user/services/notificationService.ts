import backendApi, { getBackendCsrfToken } from "../../../services/backendApi";
import type { PaginatedNotificationsResponse } from "../types/notification";

const NOTIFICATIONS_PER_PAGE = 8;

export function getEndUserNotifications(page: number, unreadOnly: boolean) {
    return backendApi.get<PaginatedNotificationsResponse>("/end-user/notifications", {
        params: { page, pageSize: NOTIFICATIONS_PER_PAGE, unreadOnly },
    });
}

export async function markNotificationRead(notificationId: string) {
    const token = await getBackendCsrfToken();
    return backendApi.put(
        `/end-user/notifications/${encodeURIComponent(notificationId)}/read`,
        null,
        { headers: { "X-XSRF-TOKEN": token } },
    );
}

export async function markAllNotificationsRead() {
    const token = await getBackendCsrfToken();
    return backendApi.post(
        "/end-user/notifications/read-all",
        {},
        { headers: { "X-XSRF-TOKEN": token } },
    );
}
