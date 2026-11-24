/* eslint-disable react-refresh/only-export-components */
import { Link } from "react-router-dom";
import { Shell } from "../components/Shell.jsx";
import { api } from "../api.js";
import { Alert, Badge, Card, Spinner, cx, dateTime, maskWallet, rupiah, ui, useAsync } from "../utils.jsx";

export const txTitle = (t) =>
    t.type === "TOPUP" ? t.description || "Top up saldo"
    : t.direction === "IN" ? `Transfer dari ${t.counterpartyName ?? "-"}`
    : `Transfer ke ${t.counterpartyName ?? "-"}`;

export default function Dashboard() {
    const wallet = useAsync(() => api("/api/v1/wallets/me"), []);
    const recent = useAsync(() => api("/api/v1/wallets/me/transactions?pageSize=3"), []);

    return (
        <Shell eyebrow="PERSONAL WALLET" title="Beranda" subtitle="Selamat datang kembali.">
        <Alert>{wallet.error}</Alert>
        <div className={ui.gridMain}>
            <section className="rounded-2xl bg-brand p-5 text-white">
            {wallet.loading ? <Spinner /> : wallet.data && (
                <>
                <small className="text-xs">SALDO TERSEDIA</small>
                <div className={ui.balance}>{rupiah(wallet.data.balance)}</div>
                <p>Nomor dompet · {maskWallet(wallet.data.walletNumber)}</p>
                <span className="mt-3 inline-block rounded-full bg-white px-3 py-1 text-xs font-bold text-brand">
                    ● {wallet.data.status === "ACTIVE" ? "Aktif" : wallet.data.status}
                </span>
                </>
            )}
            </section>
            <Card flush>
            <h3 className="text-lg font-bold">Aksi cepat</h3>
            <p className="text-muted">Transaksi yang sering digunakan.</p>
            <Link className={cx(ui.btn, ui.primary)} to="/isi-saldo">+ Isi Saldo</Link>
            <Link className={cx(ui.btn, ui.soft)} to="/transfer">↗ Transfer</Link>
            </Card>
        </div>

        <Card>
            <div className={ui.between}>
            <div><h3 className="text-lg font-bold">Aktivitas terakhir</h3><p className="text-muted">Pantau pergerakan uang di dompetmu.</p></div>
            <Link className={ui.link} to="/aktivitas">Lihat semua →</Link>
            </div>
            <Alert>{recent.error}</Alert>
            {recent.loading ? <Spinner /> : recent.data?.items.length === 0 ? (
            <p className="py-4 text-center text-muted">Belum ada transaksi.</p>
            ) : (
            <div className="overflow-x-auto">
                <table className={ui.table}>
                <tbody>
                    {recent.data?.items.map((t) => (
                    <tr key={t.id}>
                        <td className={ui.td}><b>{txTitle(t)}</b><br /><small className="text-muted">{dateTime(t.createdAtUtc)}</small></td>
                        <td className={cx(ui.td, "text-muted")}>{t.direction === "IN" ? "Pemasukan" : "Pengeluaran"}</td>
                        <td className={ui.td}><b>{t.direction === "IN" ? "+" : "-"} {rupiah(t.amount)}</b></td>
                        <td className={ui.td}><Badge status={t.status} /></td>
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
