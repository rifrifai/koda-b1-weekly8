/* eslint-disable react-refresh/only-export-components */
import { Navigate, useLocation } from "react-router-dom";
import { useAuth } from "../auth.jsx";
import { Spinner } from "../utils.jsx";
import Forbidden from "../pages/Forbidden.jsx";

export const homeFor = (user) => (user.role === "ADMIN" ? "/admin" : "/beranda");

export function Protected({ roles, children }) {
    const { user, ready } = useAuth();
    const location = useLocation();

    if (!ready) return <Spinner />;
    if (!user) return <Navigate to="/login" replace state={{ from: location.pathname }} />;
    if (roles && !roles.includes(user.role)) return <Forbidden />;   // halaman akses ditolak
    return children;
}

export function GuestOnly({ children }) {
    const { user, ready } = useAuth();
    if (!ready) return <Spinner />;
    if (user) return <Navigate to={homeFor(user)} replace />;
    return children;
}

export function RootRedirect() {
    const { user, ready } = useAuth();
    if (!ready) return <Spinner />;
    return <Navigate to={user ? homeFor(user) : "/login"} replace />;
}
