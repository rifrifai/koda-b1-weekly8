import { useState } from "react";
import { Link } from "react-router-dom";
import { AuthLayout } from "../components/Shell.jsx";
import { api } from "../api.js";
import { Alert, Button, Field, Input, cx, ui } from "../utils.jsx";

export default function ForgotPassword() {
    const [email, setEmail] = useState("");
    const [result, setResult] = useState(null);
    const [error, setError] = useState("");
    const [loading, setLoading] = useState(false);

    async function submit(e) {
        e.preventDefault();
        if (!/^\S+@\S+\.\S+$/.test(email)) {
            setError("Format email tidak valid.");
            return;
        }
        setLoading(true);
        setError("");
        try {
            setResult(await api("/api/v1/auth/forgot-password", { method: "POST", body: { email }, auth: false }));
        } catch (err) {
            setError(err.message);
        } finally {
            setLoading(false);
        }
    }

    return (
        <AuthLayout headline="Lupa kata sandi?" text="Masukkan email akunmu untuk mendapatkan instruksi reset.">
        <h1 className="mb-2 text-2xl font-bold">Lupa kata sandi</h1>
        <Alert>{error}</Alert>
        {result ? (
            <>
            <Alert type="success">{result.message}</Alert>
            {/* Hanya muncul di Development: token dikembalikan backend sebagai pengganti email */}
            {result.resetToken && (
                <Link className={cx(ui.btn, ui.soft)}
                to={`/reset-password?email=${encodeURIComponent(email)}&token=${encodeURIComponent(result.resetToken)}`}>
                Lanjut reset password (mode simulasi)
                </Link>
            )}
            </>
        ) : (
            <form onSubmit={submit} noValidate>
            <Field label="Email">
                <Input value={email} onChange={(e) => setEmail(e.target.value)} placeholder="nadia@example.com" />
            </Field>
            <Button disabled={loading}>{loading ? "Memproses..." : "Kirim instruksi"}</Button>
            </form>
        )}
        <p className="text-center text-muted"><Link className={ui.link} to="/login">Kembali ke halaman masuk</Link></p>
        </AuthLayout>
    );
}
