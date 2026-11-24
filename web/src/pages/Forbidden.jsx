import { Link } from "react-router-dom";
import { useAuth } from "../auth.jsx";
import { cx, ui } from "../utils.jsx";

export default function Forbidden() {
    const { user } = useAuth();
    return (
        <div className="min-h-screen p-4">
        <div className="mx-auto my-6 max-w-md rounded-2xl bg-white p-8 text-center">
            <h2 className="mb-2 text-xl font-bold">Akses ditolak</h2>
            <p className="text-muted">Anda tidak memiliki hak akses untuk membuka halaman ini.</p>
            <Link className={cx(ui.btn, ui.primary)} to={user?.role === "ADMIN" ? "/admin" : "/beranda"}>Kembali ke beranda</Link>
        </div>
        </div>
    );
}
