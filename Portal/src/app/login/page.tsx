'use client';

import { useEffect, useState, type ElementType } from 'react';
import Link from 'next/link';
import { useRouter } from 'next/navigation';

import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Stack from '@mui/material/Stack';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';
import useMediaQuery from '@mui/material/useMediaQuery';
import Alert from '@mui/material/Alert';
import { useColorScheme, useTheme } from '@mui/material/styles';

import { BRAND } from '@/brand/tokens';
import { AuthCardWrapper } from '@/components/auth/AuthCardWrapper';
import { AuthWrapper1 } from '@/components/auth/AuthWrapper1';
import { BrandLogo } from '@/components/brand/brand-logo';
import { useTranslations } from '@/hooks/useTranslations';
import { useAuth } from '@/lib/auth/AuthProvider';
import { ApiError } from '@/lib/api/client';
import { HOME_ROUTE, REGISTER_ROUTE, RETURN_URL_PARAM, sanitizeReturnUrl } from '@/lib/routes';

function resolveReturnUrl() {
  if (typeof window === 'undefined') return HOME_ROUTE;

  const params = new URLSearchParams(window.location.search);
  return sanitizeReturnUrl(params.get(RETURN_URL_PARAM), HOME_ROUTE);
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return Boolean(value) && typeof value === 'object' && !Array.isArray(value);
}

function describeApiError(err: unknown, fallback: string) {
  if (err instanceof ApiError) {
    if (err.bodyText) {
      try {
        const data: unknown = JSON.parse(err.bodyText);
        if (isRecord(data)) {
          const maybeError = data.error;
          if (isRecord(maybeError)) {
            const msg = maybeError.message;
            if (typeof msg === 'string' && msg.trim()) return msg;
          }

          const maybeErrors = data.errors;
          if (isRecord(maybeErrors)) {
            for (const value of Object.values(maybeErrors)) {
              if (Array.isArray(value)) {
                const first = value.find((x) => typeof x === 'string' && x.trim());
                if (typeof first === 'string') return first;
              }
            }
          }
        }
      } catch {
        // ignore
      }
    }

    return err.message || fallback;
  }

  if (err instanceof Error) return err.message;
  return fallback;
}

export default function LoginPage() {
  const router = useRouter();
  const { signInWithPassword, isAuthenticated } = useAuth();
  const t = useTranslations('auth');

  const theme = useTheme();
  const downMD = useMediaQuery(theme.breakpoints.down('md'));
  const { colorScheme } = useColorScheme();
  const logoTone = colorScheme === 'dark' ? 'blanco' : 'color';

  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);

  useEffect(() => {
    if (!isAuthenticated) return;
    router.replace(resolveReturnUrl());
  }, [isAuthenticated, router]);

  async function onSubmit(e: React.FormEvent) {
    e.preventDefault();
    setError(null);
    setLoading(true);
    try {
      await signInWithPassword(email, password);
      router.replace(resolveReturnUrl());
    } catch (err) {
      setError(describeApiError(err, t('signInError')));
    } finally {
      setLoading(false);
    }
  }

  if (isAuthenticated) {
    return null;
  }

  return (
    <AuthWrapper1>
      <Stack sx={{ justifyContent: 'flex-end', minHeight: '100vh' }}>
        <Stack sx={{ justifyContent: 'center', alignItems: 'center', minHeight: 'calc(100vh - 68px)' }}>
          <Box
            sx={{
              display: 'flex',
              justifyContent: 'center',
              alignSelf: 'stretch',
              m: { xs: 1, sm: 3 },
              mb: 0,
            }}
          >
            <AuthCardWrapper>
              <Stack sx={{ alignItems: 'center', justifyContent: 'center', gap: 2 }}>
                <Box sx={{ mb: 3 }}>
                  <BrandLogo variant="stacked" tone={logoTone} size={160} priority />
                </Box>

                <Stack sx={{ alignItems: 'center', justifyContent: 'center', gap: 1 }}>
                  <Typography
                    component="h1"
                    variant={downMD ? 'h3' : 'h2'}
                    sx={{ color: 'secondary.main' }}
                  >
                    {t('title')}
                  </Typography>
                  <Typography
                    variant="caption"
                    sx={{
                      fontSize: '16px',
                      color: 'text.secondary',
                      textAlign: { xs: 'center', md: 'inherit' },
                    }}
                  >
                    {t('subtitle')}
                  </Typography>
                  <Typography
                    variant="overline"
                    sx={{
                      mt: 0.5,
                      fontSize: '0.75rem',
                      letterSpacing: '0.08em',
                      textTransform: 'none',
                      color: 'text.secondary',
                    }}
                  >
                    {BRAND.tagline}
                  </Typography>
                </Stack>

                <Box sx={{ width: 1 }}>
                  <Box component="form" onSubmit={onSubmit} sx={{ mt: 1 }}>
                    <Stack sx={{ gap: 2 }}>
                      <TextField
                        label={t('email')}
                        value={email}
                        onChange={(e) => setEmail(e.target.value)}
                        autoComplete="username"
                        fullWidth
                      />
                      <TextField
                        label={t('password')}
                        type="password"
                        value={password}
                        onChange={(e) => setPassword(e.target.value)}
                        autoComplete="current-password"
                        fullWidth
                      />

                      {error ? <Alert severity="error">{error}</Alert> : null}

                      <Button
                        fullWidth
                        size="large"
                        variant="contained"
                        color="primary"
                        type="submit"
                        disabled={loading}
                      >
                        {loading ? t('signingIn') : t('signIn')}
                      </Button>

                      <Stack direction="row" justifyContent="space-between" sx={{ pt: 0.5 }}>
                        <Typography
                          component={Link as unknown as ElementType}
                          href={REGISTER_ROUTE}
                          variant="body2"
                          sx={{
                            color: 'secondary.main',
                            fontWeight: 600,
                            textDecoration: 'none',
                            '&:hover': { color: 'primary.main', textDecoration: 'underline' },
                            '&:focus-visible': {
                              outline: '2px solid',
                              outlineColor: 'primary.main',
                              outlineOffset: 2,
                              borderRadius: 0.5,
                            },
                          }}
                        >
                          {t('createAccount')}
                        </Typography>
                      </Stack>
                    </Stack>
                  </Box>
                </Box>
              </Stack>
            </AuthCardWrapper>
          </Box>
        </Stack>
      </Stack>
    </AuthWrapper1>
  );
}
