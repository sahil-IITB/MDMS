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
    errors?: Record<string, string[]>;
}

const authApi = axios.create({
    baseURL: import.meta.env.VITE_API_BASE_URL ?? "/api",
    withCredentials: true,
    headers: {
        "Content-Type": "application/json",
    },
});

let csrfToken: string | null = null;

async function getCsrfToken(): Promise<string> {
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

export async function requestPasswordReset(email: string): Promise<void> {
    const token = csrfToken ?? await getCsrfToken();
    await authApi.post("/auth/forgot-password", { email }, {
        headers: { "X-XSRF-TOKEN": token },
    });
}

export async function submitPasswordReset(
    credentials: { email: string; token: string; newPassword: string },
): Promise<void> {
    const csrfRequestToken = csrfToken ?? await getCsrfToken();
    await authApi.post("/auth/reset-password", credentials, {
        headers: { "X-XSRF-TOKEN": csrfRequestToken },
    });
}

export function isAccountNotFoundError(error: unknown): boolean {
    return axios.isAxiosError(error) && error.response?.status === 404;
}

export function getPasswordResetErrorMessage(error: unknown): string {
    if (axios.isAxiosError<ApiProblem>(error)) {
        const problem = error.response?.data;
        const validationMessage = problem?.errors
            ? Object.values(problem.errors).flat().join(" ")
            : "";

        if (validationMessage) return validationMessage;
        if (problem?.detail) return problem.detail;
        if (problem?.title) return problem.title;
        if (!error.response) {
            return "Could not reach the authentication service. Confirm the backend is running and try again.";
        }
    }

    return "Could not reset the password. Request a new reset link and try again.";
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
