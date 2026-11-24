import { useState } from "react";
import { Link, useNavigate, useSearchParams } from "react-router-dom";
import { AuthLayout } from "../components/Shell.jsx";
import { api } from "../api.js";
import { Alert, Button, Field, Input, ui } from "../utils.jsx";

export default function ResetPassword() {
    const [params] = useSearchParams();
    const navigate = useNavigate();
    const [form, setForm] = useState({
        email: params.get("email") || "", token: params.get("token") || "", newPassword: "", confirm: "",
    });
    const [error, setError] = useState("");
    const [loading, setLoading] = useState(false);

    const set = (key) => (e) => setForm({ ...form, [key]: e.target.value });

    async function submit(e) {
        e.preventDefault();
        if (!form.email || !form.token) return setError("Email dan token wajib diisi.");
        if (!/^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).{8,}$/.test(form.newPassword))
        return setError("Password minimal 8 karakter, ada huruf besar, huruf kecil, dan angka.");
        if (form.newPassword !== form.confirm) return setError("Konfirmasi password tidak sama.");

        setLoading(true);
        setError("");
        try {
            await api("/api/v1/auth/reset-password", {
                method: "POST", auth: false,
                body: { email: form.email, token: form.token, newPassword: form.newPassword },
            });
            navigate("/login", { state: { message: "Password berhasil direset. Silakan masuk." } });
        } catch (err) {
            setError(err.message);
        } finally {
            setLoading(false);
        }
    }

    return (
        <AuthLayout headline={<>Atur ulang<br />kata sandi.</>} text="Buat kata sandi baru yang kuat untuk akunmu.">
        <h1 className="mb-2 text-2xl font-bold">Reset kata sandi</h1>
        <Alert>{error}</Alert>
        <form onSubmit={submit} noValidate>
            <Field label="Email"><Input value={form.email} onChange={set("email")} /></Field>
            <Field label="Token reset"><Input value={form.token} onChange={set("token")} /></Field>
            <Field label="Password baru"><Input type="password" value={form.newPassword} onChange={set("newPassword")} /></Field>
            <Field label="Konfirmasi password"><Input type="password" value={form.confirm} onChange={set("confirm")} /></Field>
            <Button disabled={loading}>{loading ? "Memproses..." : "Simpan password baru"}</Button>
        </form>
        <p className="text-center text-muted"><Link className={ui.link} to="/login">Kembali ke halaman masuk</Link></p>
        </AuthLayout>
    );
}
