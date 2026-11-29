import { createElement, useEffect, useState } from "react";
import ToastNotifications, { type ToastNotificationData } from "../../../shared/components/ToastNotifications/ToastNotifications";
import { getZoneRecords } from "../services/zoneAdminService";

export function useZoneData<T>(resource: string) {
    const [data, setData] = useState<T[]>([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");

    useEffect(() => {
        let active = true;
        getZoneRecords<T>(resource)
            .then((records) => {
                if (active) setData(records);
            })
            .catch(() => {
                if (active) setError(`Could not load ${resource}. Check that the JSON server is running.`);
            })
            .finally(() => {
                if (active) setLoading(false);
            });

        return () => {
            active = false;
        };
    }, [resource]);

    return { data, setData, loading, error };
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
