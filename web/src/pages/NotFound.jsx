import { Link } from "react-router-dom";
import { cx, ui } from "../utils.jsx";

export default function NotFound() {
    return (
        <div className="min-h-screen p-4">
            <div className="mx-auto my-6 max-w-md rounded-2xl bg-white p-8 text-center">
                <h2 className="mb-2 text-xl font-bold">Halaman tidak ditemukan</h2>
                <Link className={cx(ui.btn, ui.primary)} to="/">Ke beranda</Link>
            </div>
        </div>
    );
}
