import { useAppLanguage } from "../../../shared/layout/LanguageContext";
import { useEffect, useRef } from "react";
import { divIcon, latLngBounds, map, marker, tileLayer } from "leaflet";
import "leaflet/dist/leaflet.css";
import { ChartCard } from "../../../shared/components/ChartCard/ChartCard";
import { getZoneMap, type ZoneMapPoint } from "../services/analyticsService";
import { useAsync } from "../services/useEnterpriseData";
import "./EnterpriseZoneMap.css";

const zoneIcon = divIcon({ className: "enterprise-zone-marker", iconSize: [18, 18] });
const usageFormatter = new Intl.NumberFormat("en-IN", { maximumFractionDigits: 1 });

function createZonePopup(zone: ZoneMapPoint) {
    const content = document.createElement("div");
    const title = document.createElement("strong");
    title.textContent = zone.name;
    content.append(title);

    for (const detail of [
        `Users: ${zone.users}`,
        `This month: ${usageFormatter.format(zone.monthKwh)} kWh`,
        `Open critical alerts: ${zone.criticalAlerts}`,
    ]) {
        const row = document.createElement("div");
        row.textContent = detail;
        content.append(row);
    }

    return content;
}

export default function EnterpriseZoneMap() {
    const { t } = useAppLanguage();
    const host = useRef<HTMLDivElement>(null);
    const { data, loading, error } = useAsync(getZoneMap, []);

    useEffect(() => {
        if (!host.current || !data || loading || error) return;
        const zones = data.filter((zone) => zone.latitude != null && zone.longitude != null);
        if (!zones.length) return;

        const zoneMap = map(host.current, { scrollWheelZoom: false });
        tileLayer("https://tile.openstreetmap.org/{z}/{x}/{y}.png", {
            maxZoom: 19,
            attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors',
        }).addTo(zoneMap);

        const bounds = latLngBounds([]);
        for (const zone of zones) {
            if (zone.latitude == null || zone.longitude == null) continue;
            const position: [number, number] = [zone.latitude, zone.longitude];
            bounds.extend(position);

            const zoneMarker = marker(position, { icon: zoneIcon, title: zone.name })
                .bindPopup(createZonePopup(zone));
            zoneMarker.on("add", () => zoneMarker.getElement()?.setAttribute("aria-label", zone.name));
            zoneMarker.addTo(zoneMap);
        }

        zoneMap.fitBounds(bounds, { padding: [24, 24], maxZoom: 12 });
        return () => { zoneMap.remove(); };
    }, [data, loading, error]);

    return (
        <ChartCard title="Zone map" subtitle="Select a zone marker for usage, users, and critical alerts"
            height={340} loading={loading} error={error}
            isEmpty={!data?.some((zone) => zone.latitude != null && zone.longitude != null)}
            emptyMessage="Add latitude and longitude in Zone management to display markers.">
            <div ref={host} className="enterprise-zone-map" role="region" aria-label={t("Interactive zone map")} />
        </ChartCard>
    );
}
