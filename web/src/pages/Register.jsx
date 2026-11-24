import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { AuthLayout } from "../components/Shell.jsx";
import { api } from "../api.js";
import { Alert, Button, Field, Input, ui } from "../utils.jsx";

const empty = { fullName: "", userName: "", email: "", phoneNumber: "", password: "", confirm: "" };

// Validasi di browser hanya untuk kenyamanan; aturan yang sebenarnya diperiksa ulang di backend.
function validate(f) {
    const e = {};
    if (!f.fullName.trim()) e.fullName = "Nama lengkap wajib diisi";
    if (!/^[a-zA-Z0-9_.]{3,20}$/.test(f.userName)) e.userName = "3-20 karakter: huruf, angka, titik, underscore";
    if (!/^\S+@\S+\.\S+$/.test(f.email)) e.email = "Format email tidak valid";
    if (!/^[0-9]{8,15}$/.test(f.phoneNumber)) e.phoneNumber = "8-15 digit angka";
    if (!/^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).{8,}$/.test(f.password)) e.password = "Minimal 8 karakter, ada huruf besar, huruf kecil, dan angka";
    if (f.confirm !== f.password) e.confirm = "Konfirmasi password tidak sama";
    return e;
}

export default function Register() {
    const navigate = useNavigate();
    const [form, setForm] = useState(empty);
    const [errors, setErrors] = useState({});
    const [error, setError] = useState("");
    const [loading, setLoading] = useState(false);

    const set = (key) => (e) => setForm({ ...form, [key]: e.target.value });

    async function submit(e) {
        e.preventDefault();
        const found = validate(form);
        setErrors(found);
        if (Object.keys(found).length) return;

        setLoading(true);
        setError("");
        try {
            const { confirm, ...body } = form;
            void confirm;
            await api("/api/v1/auth/register", { method: "POST", body, auth: false });
            navigate("/login", { state: { message: "Akun berhasil dibuat. Silakan masuk." } });
        } catch (err) {
            setError(err.message);
        } finally {
            setLoading(false);
        }
    }

    const field = (key, label, placeholder, type = "text") => (
        <Field label={label} error={errors[key]}>
            <Input type={type} value={form[key]} onChange={set(key)} placeholder={placeholder} />
        </Field>
    );

    return (
        <AuthLayout headline={<>Satu akun,<br />satu dompet.</>} text="Dompet digital akan otomatis dibuat setelah pendaftaran berhasil.">
            <h1 className="text-2xl font-bold">Buat akun KodaWallet</h1>
            <p className="mb-2 text-muted">Isi data pribadi untuk mulai menggunakan dompet.</p>
            <Alert>{error}</Alert>
            <form onSubmit={submit} noValidate>
                <div className="grid gap-x-4 sm:grid-cols-2">
                {field("fullName", "Nama lengkap", "Nadia Putri")}
                {field("userName", "Username", "nadia")}
                {field("email", "Email", "nadia@example.com", "email")}
                {field("phoneNumber", "Nomor telepon", "081234567890")}
                {field("password", "Password", "Minimal 8 karakter", "password")}
                {field("confirm", "Konfirmasi password", "Ulangi password", "password")}
                </div>
                <p className="text-muted">Akun baru mendapatkan dompet aktif dengan saldo Rp0.</p>
                <Button disabled={loading}>{loading ? "Memproses..." : "Buat akun"}</Button>
            </form>
            <p className="text-center text-muted">Sudah terdaftar? <Link className={ui.link} to="/login">Masuk</Link></p>
        </AuthLayout>
    );
}
