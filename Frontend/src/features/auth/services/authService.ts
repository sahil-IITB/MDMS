import axios from "axios";
import authApi, { getBackendCsrfToken } from "../../../services/backendApi";

export interface AuthUser {
    id: string;
    email: string;
    displayName: string;
    roles: string[];
}

interface ApiProblem {
    title?: string;
    detail?: string;
    errors?: Record<string, string[]>;
}

let csrfToken: string | null = null;
let verifiedSignIn: { key: string; user: AuthUser } | undefined;

export async function getCsrfToken(): Promise<string> {
    csrfToken = await getBackendCsrfToken();
    return csrfToken;
}

export async function login(
    credentials: { email: string; password: string; rememberMe: boolean },
): Promise<AuthUser> {
    const token = csrfToken ?? await getCsrfToken();
    const response = await authApi.post<AuthUser>("/auth/login", credentials, {
        headers: { "X-XSRF-TOKEN": token },
    });
    localStorage.setItem(`mdms-activity-${response.data.id}`, String(Date.now()));
    return response.data;
}

export async function getCurrentUser(): Promise<AuthUser> {
    const response = await authApi.get<AuthUser>("/auth/me");
    return response.data;
}

export async function verifySignIn(): Promise<string> {
    const user = await getCurrentUser();
    const key = crypto.randomUUID();
    verifiedSignIn = { key, user };
    return key;
}

export function getVerifiedSignIn(key: unknown): AuthUser | null {
    return verifiedSignIn && verifiedSignIn.key === key ? verifiedSignIn.user : null;
}

export function clearVerifiedSignIn(key: unknown) {
    if (verifiedSignIn?.key === key) verifiedSignIn = undefined;
}

export async function logout(): Promise<void> {
    const token = await getCsrfToken();
    await authApi.post("/auth/logout", {}, {
        headers: { "X-XSRF-TOKEN": token },
    });
    csrfToken = null;
    verifiedSignIn = undefined;
}

export function isUnauthenticatedError(error: unknown): boolean {
    return axios.isAxiosError(error) && error.response?.status === 401;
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

export async function getSessionPolicy() {
    const response = await authApi.get<{ autoLogoutMinutes: number }>("/auth/session-policy");
    return response.data;
}
