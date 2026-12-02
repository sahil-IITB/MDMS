import API from "../../../services/http";

export async function getZoneRecords<T>(resource: string): Promise<T[]> {
    const response = await API.get<T[]>(`/${resource}`);
    return response.data;
}

export async function createZoneRecord<T>(resource: string, record: T): Promise<T> {
    const response = await API.post<T>(`/${resource}`, record);
    return response.data;
}

export async function updateZoneRecord<T extends { id: string }>(resource: string, record: T): Promise<T> {
    const response = await API.patch<T>(`/${resource}/${encodeURIComponent(record.id)}`, record);
    return response.data;
}
