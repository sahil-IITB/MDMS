import { createElement, useEffect, useState } from "react";
import ToastNotifications, { type ToastNotificationData } from "../../../shared/components/ToastNotifications/ToastNotifications";
import { getZoneRecords } from "../services/zoneAdminService";

export function useZoneData<T>(resource: string) {
    const [data, setData] = useState<T[]>([]);
    const [loadedResource, setLoadedResource] = useState<string>();
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");
    const [refreshKey, setRefreshKey] = useState(0);

    useEffect(() => {
        let active = true;
        getZoneRecords<T>(resource)
            .then((records) => {
                if (active) {
                    setData(records);
                    setError("");
                }
            })
            .catch(() => {
                if (active) setError(`Could not load ${resource}. Check your connection and zone access.`);
            })
            .finally(() => {
                if (active) {
                    setLoadedResource(resource);
                    setLoading(false);
                }
            });

        return () => {
            active = false;
        };
    }, [resource, refreshKey]);

    const refresh = () => {
        setLoading(true);
        setError("");
        setRefreshKey((current) => current + 1);
    };
    return { data, setData, loading: loading || loadedResource !== resource, error, refresh };
}

export function useZoneToasts() {
    const [toasts, setToasts] = useState<ToastNotificationData[]>([]);
    const dismiss = (id: string) => setToasts((current) => current.filter((toast) => toast.id !== id));
    const notify = (message: string, type: ToastNotificationData["type"] = "success") => {
        const id = `${Date.now()}-${Math.random()}`;
        setToasts((current) => [...current, { id, message, type }]);
    };
    const container = createElement(ToastNotifications, { notifications: toasts, onDismiss: dismiss });
    return { notify, container };
}
