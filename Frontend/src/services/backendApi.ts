import axios from "axios";

const backendApi = axios.create({
    baseURL: import.meta.env.VITE_API_BASE_URL ?? "/api",
    withCredentials: true,
    headers: {
        "Content-Type": "application/json",
    },
});

export async function getBackendCsrfToken() {
    const response = await backendApi.get<{ requestToken: string }>("/auth/csrf");
    return response.data.requestToken;
}

export default backendApi;
