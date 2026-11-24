import { Link } from "react-router-dom";
import { Shell } from "../components/Shell.jsx";
import { api } from "../api.js";
import { Alert, Badge, Card, Spinner, cx, ui, useAsync } from "../utils.jsx";

export default function AdminSummary() {
    const summary = useAsync(() => api("/api/v1/users/summary"), []);
    const latest = useAsync(() => api("/api/v1/users?pageSize=4"), []);
    const s = summary.data;
    const activePercent = s && s.totalUsers ? ((s.activeUsers / s.totalUsers) * 100).toFixed(1).replace(".", ",") : "0";

    const stat = (label, value, note) => (
        <Card flush>
        <small className="text-[11px] font-semibold text-muted">{label}</small>
        <div className={ui.balanceSm}>{value}</div>
        <small className="text-brand">{note}</small>
        </Card>
    );

    return (
        <Shell eyebrow="ADMIN AREA" title="Ringkasan platform" subtitle="Pantau pertumbuhan pengguna dan status akun.">
        <Alert>{summary.error}</Alert>
        {summary.loading ? <Spinner /> : s && (
            <div className="mb-4 grid gap-4 md:grid-cols-3">
            {stat("TOTAL PENGGUNA", s.totalUsers, `+ ${s.newThisMonth} bulan ini`)}
            {stat("AKUN AKTIF", s.activeUsers, `${activePercent}% dari seluruh akun`)}
            {stat("AKUN DITANGGUHKAN", s.suspendedUsers, "Perlu pemantauan")}
            </div>
        )}

        <Card>
            <div className={ui.between}>
            <h3 className="text-lg font-bold">Pengguna terbaru</h3>
            <Link className={ui.link} to="/admin/pengguna">Lihat semua →</Link>
            </div>
            <Alert>{latest.error}</Alert>
            {latest.loading ? <Spinner /> : latest.data?.items.length === 0 ? <p className="py-4 text-center text-muted">Belum ada pengguna.</p> : (
            <div className="overflow-x-auto">
                <table className={ui.table}>
                <tbody>
                    {latest.data?.items.map((u) => (
                    <tr key={u.id}>
                        <td className={ui.td}><b>{u.fullName}</b></td>
                        <td className={cx(ui.td, "text-muted")}>{u.email}</td>
                        <td className={ui.td}><Badge status={u.status} /></td>
                    </tr>
                    ))}
                </tbody>
                </table>
            </div>
            )}
        </Card>
        </Shell>
    );
}
