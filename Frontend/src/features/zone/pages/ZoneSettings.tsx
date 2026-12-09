import { useAppLanguage } from "../../../shared/layout/LanguageContext";
import { useState, type FormEvent } from "react";
import { Clock3, MapPin, ShieldCheck } from "lucide-react";
import PageHeader from "../../../shared/components/PageHeader/PageHeader";
import Button from "../../../shared/components/Button/Button";
import type { ZoneProfile, ZoneSettingsDefaults } from "../types/zoneAdmin";
import { updateZoneRecord } from "../services/zoneAdminService";
import { ZoneShell, Panel } from "../components/ZoneShared";
import { useZoneData, useZoneToasts } from "../components/ZoneHooks";
import "./ZoneSettings.css";

export function ZoneSettings() {
    const { t } = useAppLanguage();
    const { data: profiles, setData: setProfiles, loading, error } = useZoneData<ZoneProfile>("zones");
    const { data: defaults } = useZoneData<ZoneSettingsDefaults>("zoneSettingsDefaults");
    const profile = profiles[0];
    const [saving, setSaving] = useState(false);
    const { notify, container } = useZoneToasts();
    const update = <K extends keyof ZoneProfile,>(key: K, value: ZoneProfile[K]) => setProfiles((current) => current.map((item, index) => index === 0 ? { ...item, [key]: value } : item));
    const save = async (event: FormEvent<HTMLFormElement>) => { event.preventDefault(); if (!profile) return; setSaving(true); try { const saved = await updateZoneRecord("zones", profile); setProfiles([saved]); notify("Zone settings have been saved."); } catch { notify("Could not save zone settings. Please try again.", "error"); } finally { setSaving(false); } };
    const reset = async () => { if (!profile || !defaults[0]) return; setSaving(true); try { const saved = await updateZoneRecord("zones", { ...profile, ...defaults[0], id: profile.id }); setProfiles([saved]); notify("Zone settings restored to defaults.", "info"); } catch { notify("Could not restore zone settings. Please try again.", "error"); } finally { setSaving(false); } };
    return <ZoneShell>{container}<PageHeader title="Zone settings" description={`Configure operational preferences for ${profile?.name ?? "your zone"}`} actions={<Button variant="outline" onClick={reset} disabled={!profile || saving}>Restore defaults</Button>} />
        {error ? <p>{error}</p> : loading || !profile ? <p>Loading zone settings…</p> : <form className="za-settings" onSubmit={save}>
            <Panel title="Zone profile" subtitle="Details used across operations and reports"><div className="za-settings-grid"><div className="za-static-field"><span>{t("Zone name")}</span><strong>{profile.name}</strong></div><div className="za-static-field"><span>Zone code</span><strong>{profile.code}</strong></div><div className="za-static-field"><span>Region</span><strong>{profile.region}</strong></div><div className="za-static-field"><span>Zone administrator</span><strong>{profile.administrator}</strong></div></div><div className="za-settings-hint"><MapPin size={16} /> Zone profile details are managed by the enterprise administrator.</div></Panel>
            <Panel title="Meter operations" subtitle="Set how often meters communicate and when maintenance is planned"><div className="za-settings-grid"><label className="za-field"><span>Meter sync interval</span><select value={profile.syncInterval} onChange={(event) => update("syncInterval", event.target.value)}><option>5 minutes</option><option>15 minutes</option><option>30 minutes</option><option>1 hour</option></select><small>Applies to connected smart meters.</small></label><label className="za-field"><span>Maintenance window</span><select value={profile.maintenanceWindow} onChange={(event) => update("maintenanceWindow", event.target.value)}><option>00:00–02:00</option><option>02:00–04:00</option><option>04:00–06:00</option><option>Custom schedule</option></select><small>Preferred period for planned service work.</small></label><label className="za-field"><span>Usage alert threshold</span><div className="za-input-suffix"><input type="number" min="5" max="100" value={profile.alertThreshold} onChange={(event) => update("alertThreshold", event.target.value)} /><span>% above average</span></div><small>Notify the team when daily consumption exceeds its 30-day average.</small></label></div></Panel>
            <Panel title="Notifications" subtitle="Choose which operational updates your team receives"><div className="za-toggle-list"><label className="za-toggle-row"><span><strong>Email alerts</strong><small>Critical incidents, offline meters, and service updates.</small></span><input type="checkbox" checked={profile.emailAlerts} onChange={(event) => update("emailAlerts", event.target.checked)} /></label><label className="za-toggle-row"><span><strong>SMS alerts</strong><small>Send critical alerts to on-call zone staff by text.</small></span><input type="checkbox" checked={profile.smsAlerts} onChange={(event) => update("smsAlerts", event.target.checked)} /></label><label className="za-toggle-row"><span><strong>Weekly zone report</strong><small>Email a summary of energy usage and meter health every Monday.</small></span><input type="checkbox" checked={profile.weeklyReport} onChange={(event) => update("weeklyReport", event.target.checked)} /></label></div></Panel>
            <Panel title="Data & privacy" subtitle="Operational data handling information"><div className="za-data-notice"><ShieldCheck size={20} /><div><strong>Zone scoped access</strong><p>Team members can access customer and meter records assigned to this zone. Enterprise-level retention and security policies are managed centrally.</p></div></div><div className="za-data-notice"><Clock3 size={20} /><div><strong>Reading retention</strong><p>Meter readings are retained according to the organization data policy. Contact your enterprise administrator for retention or export requests.</p></div></div></Panel>
            <div className="za-settings-actions"><span>Changes apply to this zone only.</span><Button type="submit" disabled={saving}>{saving ? "Saving…" : "Save settings"}</Button></div>
        </form>}
    </ZoneShell>;
}
