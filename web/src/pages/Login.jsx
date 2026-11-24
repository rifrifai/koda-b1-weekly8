import { useState } from "react";
import { Link, useLocation, useNavigate } from "react-router-dom";
import { AuthLayout } from "../components/Shell.jsx";
import { useAuth } from "../auth.jsx";
import { Alert, Button, Field, Input, ui } from "../utils.jsx";

export default function Login() {
    const { login, notice } = useAuth();
    const navigate = useNavigate();
    const location = useLocation();
    const [form, setForm] = useState({ identifier: "", password: "" });
    const [error, setError] = useState("");
    const [loading, setLoading] = useState(false);

    const set = (key) => (e) => setForm({ ...form, [key]: e.target.value });

    async function submit(e) {
        e.preventDefault();
        if (!form.identifier.trim() || !form.password) {
        setError("Email/username dan password wajib diisi.");
        return;
        }
        setLoading(true);
        setError("");
        try {
        await login(form.identifier.trim(), form.password);
        navigate("/", { replace: true });     // "/" mengarahkan sesuai role
        } catch (err) {
        setError(err.message);
        } finally {
        setLoading(false);
        }
    }

    return (
        <AuthLayout headline={<>Uangmu,<br />lebih terarah.</>} text="Kelola saldo, kirim uang, dan lihat setiap transaksi dalam satu tempat.">
        <h1 className="text-2xl font-bold">Selamat datang kembali</h1>
        <p className="mb-2 text-muted">Masuk untuk melanjutkan ke dompetmu.</p>
        <Alert type="success">{location.state?.message}</Alert>
        <Alert type="info">{notice}</Alert>
        <Alert>{error}</Alert>
        <form onSubmit={submit} noValidate>
            <Field label="Email atau username">
            <Input value={form.identifier} onChange={set("identifier")} autoComplete="username" placeholder="nadia@example.com" />
            </Field>
            <Field label="Password">
            <Input type="password" value={form.password} onChange={set("password")} autoComplete="current-password" placeholder="Password" />
            </Field>
            <p className="text-right"><Link className={ui.link} to="/forgot-password">Lupa kata sandi?</Link></p>
            <Button disabled={loading}>{loading ? "Memproses..." : "Masuk ke akun"}</Button>
        </form>
        <p className="text-center text-muted">Belum memiliki akun? <Link className={ui.link} to="/register">Daftar sekarang</Link></p>
        </AuthLayout>
    );
}
