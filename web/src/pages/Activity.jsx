import { useEffect, useState } from "react";
import { Shell } from "../components/Shell.jsx";
import { api, qs } from "../api.js";
import { Alert, Badge, Card, Input, Pagination, Spinner, cx, rupiah, ui, useAsync } from "../utils.jsx";
import { txTitle } from "./Dashboard.jsx";

const first = { search: "", type: "", status: "", dateFrom: "", dateTo: "", page: 1 };
const filterCls = "min-w-36 flex-1";

export default function Activity() {
    const [q, setQ] = useState(first);
    const [searchInput, setSearchInput] = useState("");

    useEffect(() => {
        const timer = setTimeout(() => setQ((prev) => (prev.search === searchInput ? prev : { ...prev, search: searchInput, page: 1 })), 400);
        return () => clearTimeout(timer);
    }, [searchInput]);

    const change = (key) => (e) => setQ({ ...q, [key]: e.target.value, page: 1 });

    const { data, loading, error } = useAsync(
        () => api("/api/v1/wallets/me/transactions" + qs({ ...q, pageSize: 8 })),
        [q]
    );

    return (
        <Shell eyebrow="RIWAYAT TRANSAKSI" title="Aktivitas" subtitle="Lihat riwayat transaksi dan mutasi saldo.">
        <Card>
            <h3 className="text-lg font-bold">Riwayat transaksi</h3>
            <div className="my-3.5 flex flex-wrap gap-2.5">
            <Input className="min-w-56 flex-2" placeholder="Cari nomor referensi..." value={searchInput} onChange={(e) => setSearchInput(e.target.value)} />
            <select className={cx(ui.input, filterCls)} value={q.type} onChange={change("type")}>
                <option value="">Semua tipe</option>
                <option value="TOPUP">Top up</option>
                <option value="TRANSFER">Transfer</option>
            </select>
            <select className={cx(ui.input, filterCls)} value={q.status} onChange={change("status")}>
                <option value="">Semua status</option>
                <option value="SUCCESS">Berhasil</option>
                <option value="PENDING">Menunggu</option>
                <option value="FAILED">Gagal</option>
            </select>
            <Input className={filterCls} type="date" value={q.dateFrom} onChange={change("dateFrom")} title="Dari tanggal" />
            <Input className={filterCls} type="date" value={q.dateTo} onChange={change("dateTo")} title="Sampai tanggal" />
            </div>

            <Alert>{error}</Alert>
            {loading ? <Spinner /> : data?.items.length === 0 ? (
            <p className="py-4 text-center text-muted">Tidak ada transaksi yang sesuai.</p>
            ) : (
            <div className="overflow-x-auto">
                <table className={ui.table}>
                <thead><tr><th className={ui.th}>TRANSAKSI</th><th className={ui.th}>JENIS</th><th className={ui.th}>NOMINAL</th><th className={ui.th}>STATUS</th></tr></thead>
                <tbody>
                    {data?.items.map((t) => (
                    <tr key={t.id}>
                        <td className={ui.td}><b>{txTitle(t)}</b><br /><small className="text-muted">{t.referenceNo}</small></td>
                        <td className={cx(ui.td, "text-muted")}>{t.type === "TOPUP" ? "TOP UP" : "TRANSFER"}</td>
                        <td className={ui.td}><b>{t.direction === "IN" ? "+" : "-"} {rupiah(t.amount)}</b></td>
                        <td className={ui.td}><Badge status={t.status} /></td>
                    </tr>
                    ))}
                </tbody>
                </table>
            </div>
            )}
            {data && (
            <div className={cx(ui.between, "mt-3")}>
                <small className="text-muted">Menampilkan {data.items.length} dari {data.totalCount} transaksi</small>
                <Pagination page={data.page} totalPages={data.totalPages} onChange={(p) => setQ({ ...q, page: p })} />
            </div>
            )}
        </Card>
        </Shell>
    );
}
