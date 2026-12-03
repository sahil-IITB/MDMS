import BackendAPI from "../../../services/backendApi";
import { getCsrfToken } from "../../auth/services/authService";
import type { EnterpriseSettings } from "../types/enterprise.types";

export async function getEnterpriseSettings(): Promise<EnterpriseSettings> {
    const response = await BackendAPI.get<EnterpriseSettings>("/settings");
    return response.data;
}

export async function saveEnterpriseSettings(
    settings: EnterpriseSettings,
): Promise<EnterpriseSettings> {
    const token = await getCsrfToken();
    const response = await BackendAPI.put<EnterpriseSettings>(
        "/settings",
        settings,
        { headers: { "X-XSRF-TOKEN": token } },
    );
    return response.data;
}
