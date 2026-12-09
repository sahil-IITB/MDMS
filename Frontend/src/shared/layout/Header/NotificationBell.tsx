import { useCallback, useEffect, useState } from "react";
import { Bell } from "lucide-react";
import { Link, useLocation, type LinkProps } from "react-router-dom";
import {
    getEndUserNotifications,
    markAllNotificationsRead,
    markNotificationRead,
    notificationsChangedEvent,
} from "../../../features/end-user/services/notificationService";
import backendApi, { getBackendCsrfToken } from "../../../services/backendApi";
import { useAppLanguage } from "../LanguageContext";
import type { EndUserNotification } from "../../../features/end-user/types/notification";

const closeNotificationPanel: LinkProps["onClick"] = (event) => {
    const details = event.currentTarget.closest("details");
    if (details) details.open = false;
};

type BellNotification = Pick<EndUserNotification, "id" | "title" | "message" | "isRead"> & { source?: "alert" | "audit" };

async function getNotifications(consumer: boolean): Promise<{ latest: BellNotification[]; unread: number }> {
    if (!consumer) {
        const response = await backendApi.get<{ latest: BellNotification[]; unread: number }>("/admin/notifications");
        return response.data;
    }

    const [latest, unread] = await Promise.all([getEndUserNotifications(1, false), getEndUserNotifications(1, true)]);
    return { latest: latest.data.data, unread: unread.data.items };
}

export default function NotificationBell({ role }: { role: string }) {
    const { t } = useAppLanguage();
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
        window.addEventListener("focus", refresh);
        return () => {
            window.removeEventListener(notificationsChangedEvent, refresh);
            window.removeEventListener("focus", refresh);
        };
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
            <summary aria-label={unread === undefined ? t("Notifications") : t("Notifications, {count} unread", { count: unread })}>
                <Bell size={20} />
                {!!unread && <span aria-hidden="true">{unread}</span>}
            </summary>
            <div className="header__user-menu header__notifications-panel">
                <strong>{t("Notifications")}</strong>
                {loadError && <p role="alert">{t("Could not load notifications.")}</p>}
                {saveError && <p role="alert">{t("Could not update notifications. Try again.")}</p>}
                {!loadError && unread === undefined && <p>{t("Loading…")}</p>}
                {!loadError && unread !== undefined && !notifications.length && <p>{t("No notifications yet.")}</p>}
                {!!unread && <button type="button" disabled={saving} onClick={() => void markRead()}>
                    {t("Mark all as read")}
                </button>}
                <ul>
                    {notifications.map((notification) => (
                        <li key={notification.id}>
                            <Link to={notification.source === "audit" ? "/enterprise/audit-logs" : alertPath}
                                onClick={closeNotificationPanel}>{t(notification.title)}</Link>
                            <p>{t(notification.message)}</p>
                            {!notification.isRead && <button type="button" disabled={saving}
                                onClick={() => void markRead(notification.id)}>{t("Mark as read")}</button>}
                        </li>
                    ))}
                </ul>
                <Link to={alertPath} onClick={closeNotificationPanel}>{t(consumer ? "View all notifications" : "View alerts")}</Link>
                {role === "Enterprise Admin" && (
                    <Link to="/enterprise/audit-logs" onClick={closeNotificationPanel}>{t("View audit logs")}</Link>
                )}
            </div>
        </details>
    );
}
