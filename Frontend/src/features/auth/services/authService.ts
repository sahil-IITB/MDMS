import axios from "axios";

export interface AuthUser {
    id: string;
    email: string;
    displayName: string;
    roles: string[];
}

interface CsrfResponse {
    requestToken: string;
}

interface ApiProblem {
    title?: string;
    detail?: string;
}

const authApi = axios.create({
    baseURL: import.meta.env.VITE_API_BASE_URL ?? "/api",
    withCredentials: true,
    headers: {
        "Content-Type": "application/json",
    },
});

let csrfToken: string | null = null;

export async function getCsrfToken(): Promise<string> {
    const response = await authApi.get<CsrfResponse>("/auth/csrf");
    csrfToken = response.data.requestToken;
    return csrfToken;
}

export async function login(
    credentials: { email: string; password: string; rememberMe: boolean },
): Promise<AuthUser> {
    const token = csrfToken ?? await getCsrfToken();
    const response = await authApi.post<AuthUser>("/auth/login", credentials, {
        headers: { "X-XSRF-TOKEN": token },
    });
    return response.data;
}

export function getLoginErrorMessage(error: unknown): string {
    if (axios.isAxiosError<ApiProblem>(error)) {
        if (error.response?.status === 401) {
            return error.response.data?.detail ?? "The email or password is incorrect.";
        }

        if (error.response?.data?.detail) {
            return error.response.data.detail;
        }

        if (error.response?.data?.title) {
            return error.response.data.title;
        }

        if (!error.response) {
            return "Could not reach the authentication service. Confirm the backend is running and try again.";
        }
    }

    return "Sign-in failed. Please try again.";
}
