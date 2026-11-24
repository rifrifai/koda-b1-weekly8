/* eslint-disable react-hooks/set-state-in-effect */
import { useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { Shell } from "../components/Shell.jsx";
import { api } from "../api.js";
import { Alert, Badge, Button, Card, Row, Spinner, dateOnly, initials, maskWallet, ui, useAsync } from "../utils.jsx";

export default function AdminUserDetail() {
    const { id } = useParams();
    const { data, loading, error } = useAsync(() => api(`/api/v1/users/${id}`), [id]);
    const [user, setUser] = useState(null);
    const [msg, setMsg] = useState({ type: "", text: "" });
    const [busy, setBusy] = useState(false);

    useEffect(() => setUser(data), [data]);

    async function toggle() {
        const next = user.status === "ACTIVE" ? "SUSPENDED" : "ACTIVE";
        const verb = next === "SUSPENDED" ? "menangguhkan" : "mengaktifkan";
        if (!window.confirm(`Yakin ingin ${verb} akun ${user.fullName}?`)) return;

        setBusy(true);
        setMsg({ type: "", text: "" });
        try {
        setUser(await api(`/api/v1/users/${id}/status`, { method: "PUT", body: { status: next } }));
        setMsg({ type: "success", text: `Akun berhasil ${next === "SUSPENDED" ? "ditangguhkan" : "diaktifkan"}.` });
        } catch (err) {
        setMsg({ type: "error", text: err.message });
        } finally {
        setBusy(false);
        }
    }

    return (
        <Shell eyebrow="PENGELOLAAN AKUN" title="Detail pengguna" subtitle="Informasi akun customer dan status aksesnya.">
        <Alert>{error}</Alert>
        {loading || !user ? (error ? null : <Spinner />) : (
            <div className={ui.gridMain}>
            <Card flush>
                <Link className={ui.link} to="/admin/pengguna">← Kembali ke daftar</Link>
                <div className={`${ui.between} my-4`}>
                <div className="flex items-center gap-3">
                    <span className="grid size-11 place-items-center rounded-full bg-brand font-bold text-white">{initials(user.fullName)}</span>
                    <div><h2 className="text-xl font-bold">{user.fullName}</h2><small className="text-muted">@{user.userName}</small></div>
                </div>
                <Badge status={user.status} />
                </div>
                <Row label="Nama lengkap">{user.fullName}</Row>
                <Row label="Email">{user.email}</Row>
                <Row label="Telepon">{user.phoneNumber}</Row>
                <Row label="Nomor dompet">{user.walletNumber ? maskWallet(user.walletNumber) : "-"}</Row>
                <Row label="Terdaftar sejak">{dateOnly(user.createdAtUtc)}</Row>
            </Card>
            <Card flush>
                <h3 className="mb-2 text-lg font-bold">Status akun</h3>
                <Badge status={user.status} />
                <p className="mt-2 text-muted">{user.status === "ACTIVE" ? "Menangguhkan akun akan membatasi akses dan transaksi." : "Akun ditangguhkan dan tidak dapat masuk."}</p>
                <Alert type={msg.type}>{msg.text}</Alert>
                <Button variant={user.status === "ACTIVE" ? "danger" : "primary"} onClick={toggle} disabled={busy}>
                {busy ? "Memproses..." : user.status === "ACTIVE" ? "Tangguhkan akun" : "Aktifkan akun"}
                </Button>
            </Card>
            </div>
        )}
        </Shell>
    );
}
