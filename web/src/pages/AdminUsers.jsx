import { useState } from "react";
import { Link } from "react-router-dom";
import { Shell } from "../components/Shell.jsx";
import { api, qs } from "../api.js";
import { Alert, Badge, Card, Input, Pagination, Spinner, cx, ui, useAsync } from "../utils.jsx";

export default function AdminUsers() {
    const [search, setSearch] = useState("");
    const [status, setStatus] = useState("");
    const [q, setQ] = useState({ search: "", status: "", page: 1 });

    const { data, loading, error } = useAsync(() => api("/api/v1/users" + qs({ ...q, pageSize: 8 })), [q]);

    function apply(e) {
        e.preventDefault();
        setQ({ search: search.trim(), status, page: 1 });
    }

    return (
        <Shell eyebrow="PENGELOLAAN AKUN" title="Pengguna" subtitle="Kelola akun customer, status, dan akses aplikasi.">
        <Card>
            <h3 className="text-lg font-bold">Daftar pengguna</h3>
            <p className="text-muted">Temukan akun berdasarkan nama, username, atau email.</p>
            <form className="my-3.5 flex flex-wrap items-center gap-2.5" onSubmit={apply}>
            <Input className="min-w-56 flex-2" placeholder="Cari pengguna..." value={search} onChange={(e) => setSearch(e.target.value)} />
            <select className={cx(ui.input, "min-w-36 flex-1")} value={status} onChange={(e) => setStatus(e.target.value)}>
                <option value="">Semua status</option>
                <option value="ACTIVE">Aktif</option>
                <option value="SUSPENDED">Ditangguhkan</option>
            </select>
            <button className={cx("cursor-pointer rounded-xl px-4 py-2.5 font-semibold", ui.soft)}>Filter</button>
            </form>

            <Alert>{error}</Alert>
            {loading ? <Spinner /> : data?.items.length === 0 ? <p className="py-4 text-center text-muted">Tidak ada pengguna yang sesuai.</p> : (
            <div className="overflow-x-auto">
                <table className={ui.table}>
                <thead><tr><th className={ui.th}>PENGGUNA</th><th className={ui.th}>EMAIL</th><th className={ui.th}>STATUS</th><th className={ui.th}>AKSI</th></tr></thead>
                <tbody>
                    {data?.items.map((u) => (
                    <tr key={u.id}>
                        <td className={ui.td}><b>{u.fullName}</b><br /><small className="text-muted">@{u.userName}</small></td>
                        <td className={cx(ui.td, "text-muted")}>{u.email}</td>
                        <td className={ui.td}><Badge status={u.status} /></td>
                        <td className={ui.td}><Link className={ui.link} to={`/admin/pengguna/${u.id}`}>Detail →</Link></td>
                    </tr>
                    ))}
                </tbody>
                </table>
            </div>
            )}
            {data && (
            <div className={cx(ui.between, "mt-3")}>
                <small className="text-muted">Menampilkan {data.items.length} dari {data.totalCount} akun</small>
                <Pagination page={data.page} totalPages={data.totalPages} onChange={(p) => setQ({ ...q, page: p })} />
            </div>
            )}
        </Card>
        </Shell>
    );
}
