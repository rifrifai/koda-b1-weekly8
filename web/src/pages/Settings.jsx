import { useState } from "react";
import { Shell } from "../components/Shell.jsx";
import { useAuth } from "../auth.jsx";
import { api } from "../api.js";
import { Alert, Button, Card, Field, Input, ui } from "../utils.jsx";

export default function Settings() {
    const { user, setUser } = useAuth();
    const [form, setForm] = useState({ fullName: user.fullName, email: user.email, phoneNumber: user.phoneNumber });
    const [msg, setMsg] = useState({ type: "", text: "" });
    const [saving, setSaving] = useState(false);

    const [showPw, setShowPw] = useState(false);
    const [pw, setPw] = useState({ currentPassword: "", newPassword: "", confirm: "" });
    const [pwMsg, setPwMsg] = useState({ type: "", text: "" });
    const [pwBusy, setPwBusy] = useState(false);

    async function saveProfile(e) {
        e.preventDefault();
        if (!form.fullName.trim()) return setMsg({ type: "error", text: "Nama lengkap wajib diisi." });
        if (!/^\S+@\S+\.\S+$/.test(form.email)) return setMsg({ type: "error", text: "Format email tidak valid." });
        if (!/^[0-9]{8,15}$/.test(form.phoneNumber)) return setMsg({ type: "error", text: "Nomor telepon harus 8-15 digit angka." });

        setSaving(true);
        setMsg({ type: "", text: "" });
        try {
            setUser(await api("/api/v1/profile", { method: "PUT", body: form }));
            setMsg({ type: "success", text: "Profil berhasil diperbarui." });
        } catch (err) {
            setMsg({ type: "error", text: err.message });
        } finally {
            setSaving(false);
        }
    }

    async function changePassword(e) {
        e.preventDefault();
        if (!pw.currentPassword) return setPwMsg({ type: "error", text: "Password saat ini wajib diisi." });
        if (!/^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).{8,}$/.test(pw.newPassword))
            return setPwMsg({ type: "error", text: "Password baru minimal 8 karakter, ada huruf besar, huruf kecil, dan angka." });
        if (pw.newPassword !== pw.confirm) return setPwMsg({ type: "error", text: "Konfirmasi password tidak sama." });

        setPwBusy(true);
        setPwMsg({ type: "", text: "" });
        try {
            await api("/api/v1/auth/change-password", {
                method: "POST", body: { currentPassword: pw.currentPassword, newPassword: pw.newPassword },
        });
            setPwMsg({ type: "success", text: "Password berhasil diubah." });
            setPw({ currentPassword: "", newPassword: "", confirm: "" });
        } catch (err) {
            setPwMsg({ type: "error", text: err.message });
        } finally {
            setPwBusy(false);
        }
    }

    const set = (key) => (e) => setForm({ ...form, [key]: e.target.value });
    const setP = (key) => (e) => setPw({ ...pw, [key]: e.target.value });

    return (
        <Shell eyebrow="AKUN SAYA" title="Pengaturan" subtitle="Perbarui informasi pribadi dan keamanan akun.">
        <div className={ui.gridMain}>
            <Card flush>
            <h3 className="text-lg font-bold">Informasi profil</h3>
            <p className="text-muted">Informasi ini akan tampil di profil akunmu.</p>
            <Alert type={msg.type}>{msg.text}</Alert>
            <form onSubmit={saveProfile} noValidate>
                <Field label="Nama lengkap"><Input value={form.fullName} onChange={set("fullName")} /></Field>
                <Field label="Username"><Input value={user.userName} disabled /></Field>
                <Field label="Email"><Input value={form.email} onChange={set("email")} /></Field>
                <Field label="Nomor ponsel"><Input value={form.phoneNumber} onChange={set("phoneNumber")} /></Field>
                <Button disabled={saving}>{saving ? "Menyimpan..." : "Simpan perubahan"}</Button>
            </form>
            </Card>

            <Card flush>
            <h3 className="text-lg font-bold">Keamanan akun</h3>
            <b>Kata sandi</b>
            <p className="text-muted">Ubah secara berkala untuk menjaga keamanan akunmu.</p>
            {!showPw ? (
                <Button variant="soft" onClick={() => setShowPw(true)}>Ubah kata sandi</Button>
            ) : (
                <form onSubmit={changePassword} noValidate>
                <Alert type={pwMsg.type}>{pwMsg.text}</Alert>
                <Field label="Password saat ini"><Input type="password" value={pw.currentPassword} onChange={setP("currentPassword")} /></Field>
                <Field label="Password baru"><Input type="password" value={pw.newPassword} onChange={setP("newPassword")} /></Field>
                <Field label="Konfirmasi password baru"><Input type="password" value={pw.confirm} onChange={setP("confirm")} /></Field>
                <Button disabled={pwBusy}>{pwBusy ? "Menyimpan..." : "Simpan kata sandi"}</Button>
                </form>
            )}
            </Card>
        </div>
        </Shell>
    );
}
