import { create } from 'zustand';
import { persist } from 'zustand/middleware';
import { setAccessToken } from '../lib/apiClient';
import apiClient from '../lib/apiClient';

interface User {
  id: string;
  tenantId: string;
  email?: string;
  fullName: string;
  role: string;
  branchId?: string;
}

interface Tenant {
  id: string;
  name: string;
  slug: string;
  logoUrl?: string;
  primaryColor?: string;
  secondaryColor?: string;
}

interface AuthState {
  user: User | null;
  tenant: Tenant | null;
  isAuthenticated: boolean;
  login: (email: string, password: string) => Promise<void>;
  loginWithOtp: (phone: string, otp: string) => Promise<void>;
  logout: () => Promise<void>;
  setUser: (user: User) => void;
  setTenant: (tenant: Tenant) => void;
  loadCurrentUser: () => Promise<void>;
}

// Decode JWT payload without verification (for reading claims)
function decodeJwt(token: string): Record<string, unknown> {
  try {
    const base64Url = token.split('.')[1];
    const base64 = base64Url.replace(/-/g, '+').replace(/_/g, '/');
    return JSON.parse(atob(base64));
  } catch {
    return {};
  }
}

export const useAuthStore = create<AuthState>()(
  persist(
    (set, get) => ({
      user: null,
      tenant: null,
      isAuthenticated: false,

      login: async (email: string, password: string) => {
        const response = await apiClient.post('/auth/login', { email, password });
        const { accessToken } = response.data;
        setAccessToken(accessToken);

        const claims = decodeJwt(accessToken);
        const user: User = {
          id: claims.sub as string,
          tenantId: claims.tenant_id as string,
          email,
          fullName: '',
          role: claims.role as string,
          branchId: claims.branch_id as string | undefined,
        };

        set({ user, isAuthenticated: true });
        await get().loadCurrentUser();
      },

      loginWithOtp: async (phone: string, otp: string) => {
        const response = await apiClient.post('/auth/otp/verify', { phone, otp });
        const { accessToken } = response.data;
        setAccessToken(accessToken);

        const claims = decodeJwt(accessToken);
        const user: User = {
          id: claims.sub as string,
          tenantId: claims.tenant_id as string,
          fullName: '',
          role: claims.role as string,
          branchId: claims.branch_id as string | undefined,
        };

        set({ user, isAuthenticated: true });
        await get().loadCurrentUser();
      },

      logout: async () => {
        try {
          await apiClient.post('/auth/logout');
        } catch {
          // ignore
        }
        setAccessToken(null);
        set({ user: null, tenant: null, isAuthenticated: false });
      },

      setUser: (user: User) => set({ user }),
      setTenant: (tenant: Tenant) => set({ tenant }),

      loadCurrentUser: async () => {
        try {
          const tenantRes = await apiClient.get('/tenants/current');
          set({ tenant: tenantRes.data });
        } catch {
          // ignore
        }
      },
    }),
    {
      name: 'auth-storage',
      partialize: (state) => ({
        user: state.user,
        tenant: state.tenant,
        isAuthenticated: state.isAuthenticated,
      }),
    }
  )
);

export async function requestOtp(phone: string): Promise<{ message: string; devOtp?: string }> {
  const response = await apiClient.post('/auth/otp/request', { phone });
  return response.data;
}
