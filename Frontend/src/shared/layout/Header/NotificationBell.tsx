import { useCallback, useEffect, useState } from "react";
import { Bell } from "lucide-react";
import { Link, useLocation } from "react-router-dom";
import {
    getEndUserNotifications,
    markAllNotificationsRead,
    markNotificationRead,
    notificationsChangedEvent,
} from "../../../features/end-user/services/notificationService";
import backendApi, { getBackendCsrfToken } from "../../../services/backendApi";
import type { EndUserNotification } from "../../../features/end-user/types/notification";

type BellNotification = Pick<EndUserNotification, "id" | "title" | "message" | "isRead">;

async function getNotifications(consumer: boolean): Promise<{ latest: BellNotification[]; unread: number }> {
    if (!consumer) {
        const response = await backendApi.get<{ latest: BellNotification[]; unread: number }>("/admin/notifications");
        return response.data;
    }

    const [latest, unread] = await Promise.all([getEndUserNotifications(1, false), getEndUserNotifications(1, true)]);
    return { latest: latest.data.data, unread: unread.data.items };
}

export default function NotificationBell({ role }: { role: string }) {
    const consumer = role === "Consumer";
    const alertPath = consumer ? "/user/alerts" : role === "Zone Admin" ? "/zone/alerts" : "/enterprise/alerts";
    const { pathname } = useLocation();
    const [notifications, setNotifications] = useState<BellNotification[]>([]);
    const [unread, setUnread] = useState<number>();
    const [loadError, setLoadError] = useState(false);
    const [saveError, setSaveError] = useState(false);
    const [saving, setSaving] = useState(false);
    const [revision, setRevision] = useState(0);
    const refresh = useCallback(() => setRevision((value) => value + 1), []);

    useEffect(() => {
        window.addEventListener(notificationsChangedEvent, refresh);
        return () => window.removeEventListener(notificationsChangedEvent, refresh);
    }, [refresh]);

    useEffect(() => {
        let active = true;
        getNotifications(consumer)
            .then(({ latest, unread }) => {
                if (!active) return;
                setNotifications(latest);
                setUnread(unread);
                setLoadError(false);
            })
            .catch(() => {
                if (active) setLoadError(true);
            });
        return () => { active = false; };
    }, [consumer, pathname, revision]);

    const markRead = async (id?: string) => {
        setSaving(true);
        setSaveError(false);
        try {
            if (consumer) {
                if (id) await markNotificationRead(id);
                else await markAllNotificationsRead();
            } else {
                const headers = { "X-XSRF-TOKEN": await getBackendCsrfToken() };
                if (id) await backendApi.put(`/admin/notifications/${encodeURIComponent(id)}/read`, null, { headers });
                else await backendApi.post("/admin/notifications/read-all", {}, { headers });
                refresh();
            }
        } catch {
            setSaveError(true);
        } finally {
            setSaving(false);
        }
    };

    return (
        <details className="header__notifications" onToggle={(event) => {
            if (event.currentTarget.open) refresh();
        }}>
            <summary aria-label={unread === undefined ? "Notifications" : `Notifications, ${unread} unread`}>
                <Bell size={20} />
                {!!unread && <span aria-hidden="true">{unread}</span>}
            </summary>
            <div className="header__user-menu header__notifications-panel">
                <strong>Notifications</strong>
                {loadError && <p role="alert">Could not load notifications.</p>}
                {saveError && <p role="alert">Could not update notifications. Try again.</p>}
                {!loadError && unread === undefined && <p>Loading…</p>}
                {!loadError && unread !== undefined && !notifications.length && <p>No notifications yet.</p>}
                {!!unread && <button type="button" disabled={saving} onClick={() => void markRead()}>
                    Mark all as read
                </button>}
                <ul>
                    {notifications.map((notification) => (
                        <li key={notification.id}>
                            <strong>{notification.title}</strong>
                            <p>{notification.message}</p>
                            {!notification.isRead && <button type="button" disabled={saving}
                                onClick={() => void markRead(notification.id)}>Mark as read</button>}
                        </li>
                    ))}
                </ul>
                <Link to={alertPath} onClick={(event) => {
                    const details = event.currentTarget.closest("details");
                    if (details) details.open = false;
                }}>{consumer ? "View all notifications" : "View alerts"}</Link>
            </div>
        </details>
    );
}
