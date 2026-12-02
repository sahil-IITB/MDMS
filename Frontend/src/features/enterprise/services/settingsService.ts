import API from "../../../services/http";
import { ENDPOINTS } from "../types/enterprise.constants";
import type { EnterpriseSettings } from "../types/enterprise.types";

export async function getEnterpriseSettings(): Promise<EnterpriseSettings> {
    const response = await API.get<EnterpriseSettings>(ENDPOINTS.settings);
    return response.data;
}
