const BASE = import.meta.env.VITE_API_URL || "http://localhost:5055";
const KEY = "kw_token";

export const getToken = () => sessionStorage.getItem(KEY);
export const setToken = (token) => sessionStorage.setItem(KEY, token);
export const clearToken = () => sessionStorage.removeItem(KEY);

export function tokenExpired(token) {
    try {
        const payload = JSON.parse(atob(token.split(".")[1].replace(/-/g, "+").replace(/_/g, "/")));
        return payload.exp * 1000 <= Date.now();
    } catch {
        return true;
    }
}

let unauthorizedHandler = () => {};
export const onUnauthorized = (fn) => {
    unauthorizedHandler = fn;
};

export class ApiError extends Error {
    constructor(message, status) {
        super(message);
        this.status = status;
    }
}

function messageFrom(data, status) {
    if (status === 429) return "Terlalu banyak permintaan. Coba lagi sebentar lagi.";
    if (status === 403) return data?.title || "Anda tidak memiliki akses.";
    if (data?.errors) {
        const first = Object.values(data.errors)[0];
        if (Array.isArray(first) && first.length) return first[0];
    }
    return data?.title || "Terjadi kesalahan. Silakan coba lagi.";
}

export async function api(path, { method = "GET", body, auth = true } = {}) {
    const headers = { "Content-Type": "application/json" };
    const token = getToken();
    if (auth && token) headers.Authorization = `Bearer ${token}`;

    let res;
    try {
        res = await fetch(BASE + path, { method, headers, body: body ? JSON.stringify(body) : undefined });
    } catch {
        throw new ApiError("Tidak dapat terhubung ke server.", 0);
    }

    if (res.status === 401 && auth) {
        unauthorizedHandler();
        throw new ApiError("Sesi Anda berakhir. Silakan masuk lagi.", 401);
    }

    const text = await res.text();
    let data = null;
    if (text) {
        try {
        data = JSON.parse(text);
        } catch {
        data = null;
        }
    }
    if (!res.ok) throw new ApiError(messageFrom(data, res.status), res.status);
    return data;
}

export function qs(params) {
    const p = new URLSearchParams();
    Object.entries(params).forEach(([k, v]) => {
        if (v !== "" && v !== null && v !== undefined) p.set(k, v);
    });
    const s = p.toString();
    return s ? `?${s}` : "";
}
