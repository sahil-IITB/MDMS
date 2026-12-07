export interface ZoneFormValues {
    name: string;
    adminId: string;
    adminName: string;
    adminEmail: string;
    location: string;
    pincode: string;
    description: string;
    latitude: string;
    longitude: string;
}

export type ZoneErrors = Partial<Record<keyof ZoneFormValues, string>>;

export function validateZone(values: ZoneFormValues): ZoneErrors {
    const errors: ZoneErrors = {};
    if (values.name.trim().length < 3) {
        errors.name = "Zone name must be at least 3 characters";
    }
    if (!values.adminId) errors.adminId = "Select an admin for this zone";
    if (values.adminId === "new") {
        if (!values.adminName.trim() || values.adminName.length > 140) errors.adminName = "Enter the admin’s name (up to 140 characters)";
        if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(values.adminEmail.trim()) || values.adminEmail.length > 256) {
            errors.adminEmail = "Enter a valid email address";
        }
    }
    if (!values.location.trim()) errors.location = "Location is required";
    if (!/^\d{6}$/.test(values.pincode)) {
        errors.pincode = "Pincode must be exactly 6 digits";
    }
    if (values.description.length > 200) {
        errors.description = "Description can be at most 200 characters";
    }
    if (values.latitude.trim() || values.longitude.trim()) {
        if (!values.latitude.trim() || !Number.isFinite(Number(values.latitude)) || Math.abs(Number(values.latitude)) > 90) {
            errors.latitude = "Enter a latitude between -90 and 90";
        }
        if (!values.longitude.trim() || !Number.isFinite(Number(values.longitude)) || Math.abs(Number(values.longitude)) > 180) {
            errors.longitude = "Enter a longitude between -180 and 180";
        }
    }
    return errors;
}
