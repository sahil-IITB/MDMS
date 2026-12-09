import { useAppLanguage } from "../../../shared/layout/LanguageContext";
import { useEffect, useState, type FormEvent, type ReactNode } from "react";
import { isAxiosError } from "axios";
import { useSearchParams } from "react-router-dom";
import { Bell, Check, Eye, EyeOff, LockKeyhole, UserRound } from "lucide-react";
import Button from "../../../shared/components/Button/Button";
import EmptyState from "../../../shared/components/EmptyState/EmptyState";
import FormField from "../../../shared/components/FormField/FormField";
import Loader from "../../../shared/components/Loader/Loader";
import PageHeader from "../../../shared/components/PageHeader";
import {
    changeCurrentPassword,
    getCurrentUserProfile,
    updateCurrentUserProfile,
    updateNotificationPreferences,
} from "../services/profileService";
import type { NotificationPreferences, UserProfile } from "../types/profile";
import "./ProfileSettings.css";

type ProfileTab = "profile" | "security" | "notifications";
type LoadState =
    | { status: "loading" }
    | { status: "success"; profile: UserProfile }
    | { status: "error"; message: string };

const TAB_INFO: Record<ProfileTab, { label: string; icon: ReactNode }> = {
    profile: { label: "Profile", icon: <UserRound size={17} /> },
    security: { label: "Security", icon: <LockKeyhole size={17} /> },
    notifications: { label: "Notifications", icon: <Bell size={17} /> },
};

function ProfileSettings() {
    const { t } = useAppLanguage();
    const [searchParams, setSearchParams] = useSearchParams();
    const requestedTab = searchParams.get("tab");
    const activeTab: ProfileTab =
        requestedTab === "security" || requestedTab === "notifications"
            ? requestedTab
            : "profile";
    const [loadAttempt, setLoadAttempt] = useState(0);
    const [loadState, setLoadState] = useState<LoadState>({ status: "loading" });
    const [name, setName] = useState("");
    const [email, setEmail] = useState("");
    const [phone, setPhone] = useState("");
    const [profileErrors, setProfileErrors] = useState({ name: "", phone: "" });
    const [profileMessage, setProfileMessage] = useState("");
    const [profileSaveError, setProfileSaveError] = useState("");
    const [profileSaving, setProfileSaving] = useState(false);
    const [securitySaving, setSecuritySaving] = useState(false);
    const [securitySaveError, setSecuritySaveError] = useState("");
    const [currentPassword, setCurrentPassword] = useState("");
    const [newPassword, setNewPassword] = useState("");
    const [confirmPassword, setConfirmPassword] = useState("");
    const [showPasswords, setShowPasswords] = useState(false);
    const [securityErrors, setSecurityErrors] = useState({ current: "", next: "", confirm: "" });
    const [securityMessage, setSecurityMessage] = useState("");
    const [preferences, setPreferences] = useState<NotificationPreferences>({ email: true, sms: false });
    const [notificationMessage, setNotificationMessage] = useState("");
    const [notificationSaveError, setNotificationSaveError] = useState("");
    const [notificationSaving, setNotificationSaving] = useState(false);

    useEffect(() => {
        let isCurrent = true;

        getCurrentUserProfile()
            .then((response) => {
                if (!isCurrent) return;
                const profile = response.data;
                setLoadState({ status: "success", profile });
                setName(profile.name);
                setEmail(profile.email);
                setPhone(profile.phone);
                setPreferences(profile.notificationPreferences);
            })
            .catch((error: unknown) => {
                if (isCurrent) {
                    setLoadState({
                        status: "error",
                        message: isAxiosError(error) && error.response?.status === 401
                            ? "Sign in to view your profile."
                            : "Your profile could not be loaded. Check your connection and try again.",
                    });
                }
            });

        return () => {
            isCurrent = false;
        };
    }, [loadAttempt]);

    const handleProfileSubmit = async (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        const nextErrors = { name: "", phone: "" };
        const normalizedName = name.trim();
        const normalizedPhone = phone.trim();

        if (!normalizedName) nextErrors.name = "Name is required";
        else if (normalizedName.length > 120) nextErrors.name = "Use 120 characters or fewer";
        if (!normalizedPhone) nextErrors.phone = "Phone number is required";
        else if (!/^[+\d][\d\s()-]{7,17}$/.test(normalizedPhone)) {
            nextErrors.phone = "Enter a valid phone number";
        }

        setProfileErrors(nextErrors);
        setProfileMessage("");
        setProfileSaveError("");

        if (nextErrors.name || nextErrors.phone) return;

        setProfileSaving(true);
        try {
            const response = await updateCurrentUserProfile({
                name: normalizedName,
                phone: normalizedPhone,
            });
            setName(response.data.name);
            setEmail(response.data.email);
            setPhone(response.data.phone);
            setLoadState({ status: "success", profile: response.data });
            setProfileMessage("Profile saved.");
        } catch {
            setProfileSaveError("Profile changes could not be saved. Check the API connection and try again.");
        } finally {
            setProfileSaving(false);
        }
    };

    const handleSecuritySubmit = async (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        const nextErrors = { current: "", next: "", confirm: "" };

        if (!currentPassword) nextErrors.current = "Current password is required";
        if (!newPassword) nextErrors.next = "New password is required";
        else if (newPassword.length < 8 || !/[a-z]/.test(newPassword) || !/[A-Z]/.test(newPassword) || !/\d/.test(newPassword)) {
            nextErrors.next = "Use at least 8 characters with uppercase, lowercase, and a number";
        } else if (newPassword === currentPassword) {
            nextErrors.next = "Choose a password different from your current one";
        }
        if (!confirmPassword) nextErrors.confirm = "Please confirm your new password";
        else if (newPassword !== confirmPassword) nextErrors.confirm = "Passwords do not match";

        setSecurityErrors(nextErrors);
        setSecurityMessage("");

        setSecuritySaveError("");
        if (nextErrors.current || nextErrors.next || nextErrors.confirm) return;

        setSecuritySaving(true);
        try {
            await changeCurrentPassword(currentPassword, newPassword);
            setCurrentPassword("");
            setNewPassword("");
            setConfirmPassword("");
            setSecurityMessage("Password updated.");
        } catch (error) {
            const errors = isAxiosError<{ errors?: Record<string, string[]> }>(error)
                ? error.response?.data?.errors
                : undefined;
            setSecuritySaveError(errors
                ? Object.values(errors).flat().join(" ")
                : "Password could not be updated. Try again.");
        } finally {
            setSecuritySaving(false);
        }
    };

    const handlePreferenceChange = async (key: keyof NotificationPreferences, value: boolean) => {
        const previousPreferences = preferences;
        const nextPreferences = { ...previousPreferences, [key]: value };
        setPreferences(nextPreferences);
        setNotificationMessage("");
        setNotificationSaveError("");
        setNotificationSaving(true);

        try {
            const response = await updateNotificationPreferences(nextPreferences);
            setPreferences(response.data.notificationPreferences);
            setLoadState({ status: "success", profile: response.data });
            setNotificationMessage("Notification preferences saved.");
        } catch {
            setPreferences(previousPreferences);
            setNotificationSaveError("Notification preferences could not be saved. Your previous settings were restored.");
        } finally {
            setNotificationSaving(false);
        }
    };

    return (
        <div className="profile-settings-page">
            <PageHeader
                title="Profile & Settings"
                description="Manage your personal details, account security, and notification preferences."
            />

            {loadState.status === "loading" ? (
                <div className="profile-settings-loading"><Loader size="lg" /></div>
            ) : loadState.status === "error" ? (
                <EmptyState
                    title="Profile unavailable"
                    description={loadState.message}
                    icon={<UserRound size={26} />}
                    action={<Button onClick={() => setLoadAttempt((attempt) => attempt + 1)}>Try again</Button>}
                />
            ) : (
                <section className="profile-settings-panel" aria-label={t("Profile settings")}>
                    <div className="profile-settings-tabs" role="tablist" aria-label={t("Profile settings sections")}>
                        {(Object.keys(TAB_INFO) as ProfileTab[]).map((tab) => (
                            <button
                                className={`profile-settings-tabs__tab${activeTab === tab ? " profile-settings-tabs__tab--active" : ""}`}
                                id={`profile-tab-${tab}`}
                                key={tab}
                                type="button"
                                role="tab"
                                aria-selected={activeTab === tab}
                                aria-controls={`profile-panel-${tab}`}
                                onClick={() => {
                                    setSearchParams({ tab }, { replace: true });
                                }}
                            >
                                {TAB_INFO[tab].icon}
                                {TAB_INFO[tab].label}
                            </button>
                        ))}
                    </div>

                    <div
                        className="profile-settings-content"
                        id={`profile-panel-${activeTab}`}
                        role="tabpanel"
                        aria-labelledby={`profile-tab-${activeTab}`}
                        tabIndex={0}
                    >
                        {activeTab === "profile" ? (
                            <form className="profile-settings-form" onSubmit={handleProfileSubmit} noValidate>
                                <div className="profile-settings-section-heading">
                                    <div className="profile-settings-section-heading__icon"><UserRound size={18} /></div>
                                    <div>
                                        <h2>{t("Personal information")}</h2>
                                        <p>Keep your contact details up to date.</p>
                                    </div>
                                </div>
                                <div className="profile-settings-fields">
                                    <FormField
                                        label="Full name"
                                        name="profile-name"
                                        value={name}
                                        onChange={(value) => {
                                            setName(value);
                                            setProfileErrors((errors) => ({ ...errors, name: "" }));
                                            setProfileMessage("");
                                            setProfileSaveError("");
                                        }}
                                        error={profileErrors.name}
                                        maxLength={120}
                                        required
                                    />
                                    <FormField
                                        label="Email address"
                                        name="profile-email"
                                        type="email"
                                        value={email}
                                        onChange={() => undefined}
                                        disabled
                                        helperText="This address is used for sign-in and password recovery."
                                    />
                                    <FormField
                                        label="Phone number"
                                        name="profile-phone"
                                        type="tel"
                                        value={phone}
                                        onChange={(value) => {
                                            setPhone(value);
                                            setProfileErrors((errors) => ({ ...errors, phone: "" }));
                                            setProfileMessage("");
                                            setProfileSaveError("");
                                        }}
                                        error={profileErrors.phone}
                                        required
                                    />
                                </div>
                                {profileMessage && <p className="profile-settings-message" role="status"><Check size={16} />{profileMessage}</p>}
                                {profileSaveError && <p className="profile-settings-message profile-settings-message--error" role="alert">{profileSaveError}</p>}
                                <div className="profile-settings-actions">
                                    <Button type="submit" disabled={profileSaving}>
                                        {profileSaving ? "Saving…" : "Save changes"}
                                    </Button>
                                </div>
                            </form>
                        ) : null}

                        {activeTab === "security" ? (
                            <form className="profile-settings-form" onSubmit={handleSecuritySubmit} noValidate>
                                <div className="profile-settings-section-heading">
                                    <div className="profile-settings-section-heading__icon"><LockKeyhole size={18} /></div>
                                    <div>
                                        <h2>{t("Security")}</h2>
                                        <p>Choose a strong password to protect your account.</p>
                                    </div>
                                </div>
                                <div className="profile-settings-fields profile-settings-fields--single">
                                    <FormField
                                        label="Current password"
                                        name="current-password"
                                        type={showPasswords ? "text" : "password"}
                                        value={currentPassword}
                                        onChange={(value) => {
                                            setCurrentPassword(value);
                                            setSecurityErrors((errors) => ({ ...errors, current: "" }));
                                        }}
                                        error={securityErrors.current}
                                        required
                                    />
                                    <FormField
                                        label="New password"
                                        name="new-password-settings"
                                        type={showPasswords ? "text" : "password"}
                                        value={newPassword}
                                        onChange={(value) => {
                                            setNewPassword(value);
                                            setSecurityErrors((errors) => ({ ...errors, next: "" }));
                                        }}
                                        error={securityErrors.next}
                                        helperText="At least 8 characters, including uppercase, lowercase, and a number."
                                        required
                                    />
                                    <FormField
                                        label="Confirm new password"
                                        name="confirm-password-settings"
                                        type={showPasswords ? "text" : "password"}
                                        value={confirmPassword}
                                        onChange={(value) => {
                                            setConfirmPassword(value);
                                            setSecurityErrors((errors) => ({ ...errors, confirm: "" }));
                                        }}
                                        error={securityErrors.confirm}
                                        required
                                    />
                                </div>
                                <Button
                                    type="button"
                                    variant="secondary"
                                    size="sm"
                                    className="profile-password-visibility"
                                    onClick={() => setShowPasswords((visible) => !visible)}
                                >
                                    {showPasswords ? <EyeOff size={16} /> : <Eye size={16} />}
                                    {showPasswords ? "Hide passwords" : "Show passwords"}
                                </Button>
                                {securitySaveError && <p className="profile-settings-message profile-settings-message--error" role="alert">{securitySaveError}</p>}
                                {securityMessage && <p className="profile-settings-message" role="status"><Check size={16} />{securityMessage}</p>}
                                <div className="profile-settings-actions">
                                    <Button type="submit" disabled={securitySaving}>
                                        {securitySaving ? "Updating…" : "Update password"}
                                    </Button>
                                </div>
                            </form>
                        ) : null}

                        {activeTab === "notifications" ? (
                            <div className="profile-settings-form">
                                <div className="profile-settings-section-heading">
                                    <div className="profile-settings-section-heading__icon"><Bell size={18} /></div>
                                    <div>
                                        <h2>{t("Notification preferences")}</h2>
                                        <p>Choose how you’d like to receive account updates.</p>
                                    </div>
                                </div>
                                <div className="notification-preferences">
                                    <label className="notification-preference" htmlFor="notification-email">
                                        <span className="notification-preference__copy">
                                            <strong>{t("Email notifications")}</strong>
                                            <small>Bill reminders, payment receipts, and important account updates.</small>
                                        </span>
                                        <input
                                            id="notification-email"
                                            type="checkbox"
                                            role="switch"
                                            checked={preferences.email}
                                            disabled={notificationSaving}
                                            onChange={(event) => handlePreferenceChange("email", event.target.checked)}
                                        />
                                    </label>
                                    <label className="notification-preference" htmlFor="notification-sms">
                                        <span className="notification-preference__copy">
                                            <strong>{t("SMS notifications")}</strong>
                                            <small>Time-sensitive reminders and service announcements by text.</small>
                                        </span>
                                        <input
                                            id="notification-sms"
                                            type="checkbox"
                                            role="switch"
                                            checked={preferences.sms}
                                            disabled={notificationSaving}
                                            onChange={(event) => handlePreferenceChange("sms", event.target.checked)}
                                        />
                                    </label>
                                </div>
                                {notificationMessage && <p className="profile-settings-message" role="status"><Check size={16} />{notificationMessage}</p>}
                                {notificationSaveError && <p className="profile-settings-message profile-settings-message--error" role="alert">{notificationSaveError}</p>}
                            </div>
                        ) : null}
                    </div>
                </section>
            )}
        </div>
    );
}

export default ProfileSettings;
