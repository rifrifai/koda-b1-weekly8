/* eslint-disable react-refresh/only-export-components */
/* eslint-disable react-hooks/set-state-in-effect */
import { createContext, useCallback, useContext, useEffect, useState } from "react";
import { api, clearToken, getToken, onUnauthorized, setToken, tokenExpired } from "./api.js";

const AuthContext = createContext(null);

export function AuthProvider({ children }) {
    const [user, setUser] = useState(null); 
    const [ready, setReady] = useState(false);
    const [notice, setNotice] = useState("");

    const logout = useCallback((message = "") => {
        clearToken();
        setUser(null);
        setNotice(message);
    }, []);

    useEffect(() => {
        onUnauthorized(() => logout("Sesi Anda berakhir. Silakan masuk lagi."));

        const token = getToken();
        if (!token || tokenExpired(token)) {
            clearToken();
            setReady(true);
            return;
        }
        api("/api/v1/profile")
        .then(setUser)
        .catch(() => clearToken())
        .finally(() => setReady(true));
    }, [logout]);

    async function login(identifier, password) {
        const res = await api("/api/v1/auth/login", { method: "POST", body: { identifier, password }, auth: false });
        setToken(res.accessToken);
        setUser(res.user);
        setNotice("");
    }

    return (
        <AuthContext.Provider value={{ user, ready, notice, login, logout, setUser }}>{children}</AuthContext.Provider>
    );
}

export const useAuth = () => useContext(AuthContext);
