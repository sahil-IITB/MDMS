import backendApi, { getBackendCsrfToken } from "../../../services/backendApi";
import type { PaginatedNotificationsResponse } from "../types/notification";

export const notificationsChangedEvent = "mdms:notifications-changed";

const NOTIFICATIONS_PER_PAGE = 8;

export function getEndUserNotifications(page: number, unreadOnly: boolean, search = "", descending = true) {
    return backendApi.get<PaginatedNotificationsResponse>("/end-user/notifications", {
        params: { page, pageSize: NOTIFICATIONS_PER_PAGE, unreadOnly, search: search.trim() || undefined, descending },
    });
}

export async function markNotificationRead(notificationId: string) {
    const token = await getBackendCsrfToken();
    const response = await backendApi.put(
        `/end-user/notifications/${encodeURIComponent(notificationId)}/read`,
        null,
        { headers: { "X-XSRF-TOKEN": token } },
    );
    window.dispatchEvent(new Event(notificationsChangedEvent));
    return response;
}

export async function markAllNotificationsRead() {
    const token = await getBackendCsrfToken();
    const response = await backendApi.post(
        "/end-user/notifications/read-all",
        {},
        { headers: { "X-XSRF-TOKEN": token } },
    );
    window.dispatchEvent(new Event(notificationsChangedEvent));
    return response;
}
