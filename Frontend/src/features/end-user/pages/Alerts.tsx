import { useAppLanguage } from "../../../shared/layout/LanguageContext";
import { useEndUserTableUrl } from "../services/useEndUserTableUrl";
import { useEffect, useState, type ReactNode } from "react";
import { Bell, CalendarClock, CircleCheck, Clock3, ReceiptText, Wrench, Zap } from "lucide-react";
import { useNavigate } from "react-router-dom";
import Button from "../../../shared/components/Button/Button";
import EmptyState from "../../../shared/components/EmptyState/EmptyState";
import PageHeader from "../../../shared/components/PageHeader";
import Pagination from "../../../shared/components/Pagination/Pagination";
import StatusBadge from "../../../shared/components/StatusBadge/StatusBadge";
import type { StatusBadgeVariant } from "../../../shared/components/StatusBadge/StatusBadge";
import {
    getEndUserNotifications,
    markAllNotificationsRead,
    markNotificationRead,
    notificationsChangedEvent,
} from "../services/notificationService";
import type { EndUserNotification, NotificationType } from "../types/notification";
import "./Alerts.css";

const TYPE_LABELS: Record<NotificationType, string> = {
    "bill-generated": "Bill generated",
    "payment-due": "Payment reminder",
    "payment-received": "Payment received",
    "high-consumption": "High consumption",
    maintenance: "Maintenance",
    Payment: "Payment",
    Reading: "Meter reading",
};

const TYPE_ICONS: Record<NotificationType, ReactNode> = {
    "bill-generated": <ReceiptText size={19} />,
    "payment-due": <CalendarClock size={19} />,
    "payment-received": <CircleCheck size={19} />,
    "high-consumption": <Zap size={19} />,
    maintenance: <Wrench size={19} />,
    Payment: <ReceiptText size={19} />,
    Reading: <Zap size={19} />,
};

const TYPE_VARIANTS: Record<NotificationType, StatusBadgeVariant> = {
    "bill-generated": "info",
    "payment-due": "warning",
    "payment-received": "success",
    "high-consumption": "danger",
    maintenance: "neutral",
    Payment: "info",
    Reading: "info",
};

function formatTimestamp(value: string, locale: string) {
    return new Intl.DateTimeFormat(locale, {
        day: "numeric",
        month: "short",
        year: "numeric",
        hour: "numeric",
        minute: "2-digit",
    }).format(new Date(value));
}

type NotificationsState =
    | { queryKey: string; status: "success"; notifications: EndUserNotification[]; totalPages: number; totalItems: number }
    | { queryKey: string; status: "error"; message: string }
    | null;

function Alerts() {
    const { locale, t } = useAppLanguage();
    const navigate = useNavigate();
    const table = useEndUserTableUrl("date");
    const filter = table.params.get("filter") === "unread" ? "unread" : "all";
    const { page, setPage } = table;
    const [refreshVersion, setRefreshVersion] = useState(0);
    const [requestState, setRequestState] = useState<NotificationsState>(null);
    const [mutationPending, setMutationPending] = useState(false);
    const [mutationError, setMutationError] = useState("");
    const unreadOnly = filter === "unread";
    const search = table.params.get("search") ?? "";
    const descending = table.descending;
    const queryKey = JSON.stringify([filter, page, refreshVersion, search, descending]);

    useEffect(() => {
        let isCurrent = true;

        getEndUserNotifications(page, unreadOnly, search, descending)
            .then((response) => {
                if (isCurrent) {
                    setRequestState({
                        queryKey,
                        status: "success",
                        notifications: response.data.data,
                        totalPages: response.data.pages,
                        totalItems: response.data.items,
                    });
                }
            })
            .catch(() => {
                if (isCurrent) {
                    setRequestState({
                        queryKey,
                        status: "error",
                        message: "Your notifications could not be loaded. Please try again later.",
                    });
                }
            });

        return () => {
            isCurrent = false;
        };
    }, [page, queryKey, unreadOnly, search, descending]);

    useEffect(() => {
        const refresh = () => setRefreshVersion((version) => version + 1);
        window.addEventListener(notificationsChangedEvent, refresh);
        return () => window.removeEventListener(notificationsChangedEvent, refresh);
    }, []);

    const currentRequest = requestState?.queryKey === queryKey ? requestState : null;
    const loading = currentRequest === null;
    const notifications = currentRequest?.status === "success" ? currentRequest.notifications : [];
    const totalPages = currentRequest?.status === "success" ? currentRequest.totalPages : 0;
    const totalItems = currentRequest?.status === "success" ? currentRequest.totalItems : 0;
    const error = currentRequest?.status === "error" ? currentRequest.message : "";

    const chooseFilter = (nextFilter: "all" | "unread") => {
        table.filter("filter", nextFilter === "unread" ? nextFilter : "");
    };

    const refreshAfterRead = () => {
        if (unreadOnly) setPage(1);
    };

    const handleMarkRead = async (notificationId: string) => {
        if (mutationPending) return;
        setMutationPending(true);
        setMutationError("");
        try {
            await markNotificationRead(notificationId);
            refreshAfterRead();
        } catch {
            setMutationError("Could not update this notification. Please try again.");
        } finally {
            setMutationPending(false);
        }
    };

    const handleMarkAllRead = async () => {
        if (mutationPending) return;
        setMutationPending(true);
        setMutationError("");
        try {
            await markAllNotificationsRead();
            refreshAfterRead();
        } catch {
            setMutationError("Could not update your notifications. Please try again.");
        } finally {
            setMutationPending(false);
        }
    };

    const hasUnreadNotifications = notifications.some((notification) => !notification.isRead);

    return (
        <div className="end-user-alerts">
            <PageHeader
                title="Alerts & notifications"
                description="Stay up to date with your bills, payments, meter activity, and service updates."
            />

            <section className="alerts-panel" aria-label={t("Notifications")}>
                <div className="alerts-panel__header">
                    <div className="alerts-panel__heading">
                        <span className="alerts-panel__icon"><Bell size={19} /></span>
                        <div>
                            <h2>{t("Notifications")}</h2>
                            <p aria-live="polite">{loading ? t("Loading notifications…") : t(filter === "unread" ? "{count} unread notifications" : "{count} notifications", { count: totalItems })}</p>
                        </div>
                    </div>
                    <div className="alerts-filter" role="group" aria-label={t("Filter notifications")}>
                        <Button
                            type="button"
                            size="sm"
                            variant={filter === "all" ? "primary" : "outline"}
                            aria-pressed={filter === "all"}
                            onClick={() => chooseFilter("all")}
                        >
                            All
                        </Button>
                        <Button
                            type="button"
                            size="sm"
                            variant={filter === "unread" ? "primary" : "outline"}
                            aria-pressed={filter === "unread"}
                            onClick={() => chooseFilter("unread")}
                        >
                            Unread
                        </Button>
                    </div>
                    <div className="alerts-filter">
                        <input className="alerts-query-control" type="search" aria-label={t("Search notifications")}
                            value={search} maxLength={120} placeholder={t("Search notifications")}
                            onChange={(event) => table.filter("search", event.target.value)} />
                        <select className="alerts-query-control" aria-label={t("Notification order")} value={descending ? "desc" : "asc"}
                            onChange={(event) => table.filter("order", event.target.value)}>
                            <option value="desc">{t("Newest first")}</option>
                            <option value="asc">{t("Oldest first")}</option>
                        </select>
                    </div>
                    {hasUnreadNotifications && (
                        <Button
                            type="button"
                            size="sm"
                            variant="outline"
                            disabled={mutationPending}
                            onClick={() => void handleMarkAllRead()}
                        >
                            Mark all as read
                        </Button>
                    )}
                </div>

                {mutationError ? <div className="alerts-error" role="alert">{t(mutationError)}</div> : null}
                {error ? (
                    <div className="alerts-error" role="alert">{t(error)}</div>
                ) : currentRequest?.status === "success" && notifications.length === 0 ? (
                    <EmptyState
                        className="alerts-empty"
                        title={filter === "unread" ? "You’re all caught up" : "No notifications yet"}
                        description={filter === "unread" ? "You don’t have any unread notifications." : "New bill, payment, and meter updates will appear here."}
                        icon={<Bell size={26} />}
                    />
                ) : (
                    <div className="alerts-list" aria-busy={loading}>
                        {loading ? (
                            <div className="alerts-loading" role="status"><Clock3 size={18} /> {t("Loading notifications…")}</div>
                        ) : notifications.map((notification) => (
                            <article
                                className={`alert-item${notification.isRead ? "" : " alert-item--unread"}`}
                                key={notification.id}
                            >
                                <span className={`alert-item__type-icon alert-item__type-icon--${notification.type}`} aria-hidden="true">
                                    {TYPE_ICONS[notification.type]}
                                </span>
                                <div className="alert-item__content">
                                    <div className="alert-item__title-row">
                                        <h3>{t(notification.title)}</h3>
                                        {!notification.isRead && <span className="alert-item__unread-dot" aria-label={t("Unread")} />}
                                    </div>
                                    <p className="alert-item__message">{t(notification.message)}</p>
                                    <div className="alert-item__meta">
                                        <StatusBadge status={notification.type} variant={TYPE_VARIANTS[notification.type]}>
                                            {TYPE_LABELS[notification.type]}
                                        </StatusBadge>
                                        <span className="alert-item__time"><Clock3 size={13} />{formatTimestamp(notification.createdAt, locale)}</span>
                                    </div>
                                </div>
                                {notification.actionLabel && notification.actionTo || !notification.isRead ? (
                                    <div className="alert-item__actions">
                                        {notification.actionLabel && notification.actionTo ? (
                                            <Button
                                                type="button"
                                                variant="outline"
                                                size="sm"
                                                className="alert-item__action"
                                                onClick={() => {
                                                    if (notification.actionTo) navigate(notification.actionTo === "/user/readings" ? "/user/meter-data" : notification.actionTo);
                                                }}
                                            >
                                                {notification.actionLabel}
                                            </Button>
                                        ) : null}
                                        {!notification.isRead ? (
                                            <Button
                                                type="button"
                                                variant="outline"
                                                size="sm"
                                                className="alert-item__action"
                                                disabled={mutationPending}
                                                onClick={() => void handleMarkRead(notification.id)}
                                            >
                                                Mark as read
                                            </Button>
                                        ) : null}
                                    </div>
                                ) : null}
                            </article>
                        ))}
                    </div>
                )}

                {totalItems > 0 ? (
                    <footer className="alerts-panel__footer">
                        <span>{t(descending ? "Notifications are shown newest first." : "Notifications are shown oldest first.")}</span>
                        <Pagination currentPage={page} totalPages={totalPages} onPageChange={setPage} />
                    </footer>
                ) : null}
            </section>
        </div>
    );
}

export default Alerts;
