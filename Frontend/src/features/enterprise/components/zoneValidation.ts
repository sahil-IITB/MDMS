export interface ZoneFormValues {
    name: string;
    adminId: string;
    location: string;
    pincode: string;
    description: string;
}

export type ZoneErrors = Partial<Record<keyof ZoneFormValues, string>>;

export function validateZone(values: ZoneFormValues): ZoneErrors {
    const errors: ZoneErrors = {};
    if (values.name.trim().length < 3) {
        errors.name = "Zone name must be at least 3 characters";
    }
    if (!values.adminId) errors.adminId = "Select an admin for this zone";
    if (!values.location.trim()) errors.location = "Location is required";
    if (!/^\d{6}$/.test(values.pincode)) {
        errors.pincode = "Pincode must be exactly 6 digits";
    }
    if (values.description.length > 200) {
        errors.description = "Description can be at most 200 characters";
    }
    return errors;
}
