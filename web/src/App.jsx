import { Route, Routes } from "react-router-dom";
import { GuestOnly, Protected, RootRedirect } from "./components/Guard.jsx";
import Login from "./pages/Login.jsx";
import Register from "./pages/Register.jsx";
import ForgotPassword from "./pages/ForgotPassword.jsx";
import ResetPassword from "./pages/ResetPassword.jsx";
import Dashboard from "./pages/Dashboard.jsx";
import TopUp from "./pages/TopUp.jsx";
import Transfer from "./pages/Transfer.jsx";
import Activity from "./pages/Activity.jsx";
import Settings from "./pages/Settings.jsx";
import AdminSummary from "./pages/AdminSummary.jsx";
import AdminUsers from "./pages/AdminUsers.jsx";
import AdminUserDetail from "./pages/AdminUserDetail.jsx";
import NotFound from "./pages/NotFound.jsx";

const customer = (page) => <Protected roles={["CUSTOMER"]}>{page}</Protected>;
const admin = (page) => <Protected roles={["ADMIN"]}>{page}</Protected>;

export default function App() {
    return ( 
        <Routes>
        <Route path="/" element={<RootRedirect />} />

        {/* Publik */}
        <Route path="/login" element={<GuestOnly><Login /></GuestOnly>} />
        <Route path="/register" element={<GuestOnly><Register /></GuestOnly>} />
        <Route path="/forgot-password" element={<ForgotPassword />} />
        <Route path="/reset-password" element={<ResetPassword />} />

        {/* CUSTOMER */}
        <Route path="/beranda" element={customer(<Dashboard />)} />
        <Route path="/isi-saldo" element={customer(<TopUp />)} />
        <Route path="/transfer" element={customer(<Transfer />)} />
        <Route path="/aktivitas" element={customer(<Activity />)} />
        <Route path="/pengaturan" element={customer(<Settings />)} />

        {/* ADMIN */}
        <Route path="/admin" element={admin(<AdminSummary />)} />
        <Route path="/admin/pengguna" element={admin(<AdminUsers />)} />
        <Route path="/admin/pengguna/:id" element={admin(<AdminUserDetail />)} />
        <Route path="/admin/profil" element={admin(<Settings />)} />

        <Route path="*" element={<NotFound />} />
        </Routes>
    );
}
