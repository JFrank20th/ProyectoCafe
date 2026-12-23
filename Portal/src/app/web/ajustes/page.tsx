'use client';

import { useEffect, useMemo, useState } from 'react';

import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import CardHeader from '@mui/material/CardHeader';
import FormControlLabel from '@mui/material/FormControlLabel';
import Stack from '@mui/material/Stack';
import Switch from '@mui/material/Switch';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';

import { useTranslations } from '@/hooks/useTranslations';
import { useAuth } from '@/lib/auth/AuthProvider';
import {
  getAdminSiteSettings,
  resolveWebError,
  updateAdminSiteSettings,
} from '@/lib/web/api';
import {
  buildSiteSettingsPayload,
  emptySiteSettingsFormValues,
  siteSettingsToFormValues,
  validateSiteSettingsForm,
  type SiteSettingsFormValues,
} from '@/lib/web/settings';

export default function WebAjustesPage() {
  const tw = useTranslations('web');
  const nav = useTranslations('navigation');
  const { has } = useAuth();

  const canView = has('Web.Ajustes', 'Ver');
  const canEdit = has('Web.Ajustes', 'Editar');

  const [values, setValues] = useState<SiteSettingsFormValues>(emptySiteSettingsFormValues);
  const [existe, setExiste] = useState(true);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [saveError, setSaveError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [validationErrors, setValidationErrors] = useState<string[]>([]);

  const errorMessages = useMemo(
    () => ({
      conflict: tw('conflictError'),
      forbidden: tw('forbiddenError'),
      notFound: tw('notFoundError'),
    }),
    [tw],
  );

  useEffect(() => {
    if (!canView) {
      setLoading(false);
      return;
    }

    let cancelled = false;
    setLoading(true);
    setLoadError(null);

    void (async () => {
      try {
        const settings = await getAdminSiteSettings();
        if (!cancelled) {
          setValues(siteSettingsToFormValues(settings));
          setExiste(settings.existe);
        }
      } catch (failure) {
        if (!cancelled) setLoadError(resolveWebError(failure, tw('loadError'), errorMessages));
      } finally {
        if (!cancelled) setLoading(false);
      }
    })();

    return () => {
      cancelled = true;
    };
  }, [canView, errorMessages, tw]);

  function updateField<K extends keyof SiteSettingsFormValues>(
    key: K,
    value: SiteSettingsFormValues[K],
  ) {
    setValues((current) => ({ ...current, [key]: value }));
  }

  async function save() {
    if (!canEdit || saving) return;
    setSuccess(null);
    setSaveError(null);

    const errors = validateSiteSettingsForm(values);
    setValidationErrors(errors);
    if (errors.length > 0) return;

    setSaving(true);
    try {
      const updated = await updateAdminSiteSettings(buildSiteSettingsPayload(values));
      setValues(siteSettingsToFormValues(updated));
      setExiste(updated.existe);
      setSuccess(tw('savedSuccess'));
    } catch (failure) {
      setSaveError(resolveWebError(failure, tw('saveError'), errorMessages));
    } finally {
      setSaving(false);
    }
  }

  if (!canView) {
    return (
      <Stack spacing={1}>
        <Typography variant="h4">{nav('ajustesWeb')}</Typography>
        <Typography variant="body2" color="text.secondary">
          {tw('noPermission')}
        </Typography>
      </Stack>
    );
  }

  const disabled = !canEdit || saving || loading;

  return (
    <Stack spacing={2}>
      <Stack
        direction={{ xs: 'column', sm: 'row' }}
        alignItems={{ xs: 'flex-start', sm: 'center' }}
        justifyContent="space-between"
        spacing={2}
      >
        <Box>
          <Typography variant="h4">{nav('ajustesWeb')}</Typography>
          <Typography variant="body2" color="text.secondary">
            {tw('subtitleSettings')}
          </Typography>
        </Box>
        <Button variant="contained" onClick={() => void save()} disabled={disabled}>
          {saving ? tw('saving') : tw('save')}
        </Button>
      </Stack>

      {loading ? (
        <Typography variant="body2" color="text.secondary">
          {tw('loading')}
        </Typography>
      ) : null}
      {!canEdit && !loading ? <Alert severity="info">{tw('readOnlyNotice')}</Alert> : null}
      {!existe && !loading ? <Alert severity="info">{tw('settingsNotCreated')}</Alert> : null}
      {loadError ? <Alert severity="error">{loadError}</Alert> : null}
      {saveError ? <Alert severity="error">{saveError}</Alert> : null}
      {success ? (
        <Alert severity="success" onClose={() => setSuccess(null)}>
          {success}
        </Alert>
      ) : null}
      {validationErrors.length > 0 ? (
        <Alert severity="warning">
          <Typography variant="body2" sx={{ fontWeight: 600 }}>
            {tw('validationErrorsTitle')}
          </Typography>
          <Box component="ul" sx={{ m: 0, pl: 2.5 }}>
            {validationErrors.map((key) => (
              <li key={key}>
                <Typography variant="body2">{tw(key)}</Typography>
              </li>
            ))}
          </Box>
        </Alert>
      ) : null}

      {!loadError ? (
        <Box
          sx={{
            display: 'grid',
            gridTemplateColumns: { xs: '1fr', lg: '1fr 1fr' },
            gap: 2,
          }}
        >
          <Card variant="outlined">
            <CardHeader title={tw('shippingSettingsTitle')} />
            <CardContent sx={{ pt: 0 }}>
              <Stack spacing={2}>
                <TextField
                  size="small"
                  label={tw('shippingFee')}
                  value={values.tarifaEnvio}
                  onChange={(event) => updateField('tarifaEnvio', event.target.value)}
                  disabled={disabled}
                  helperText={tw('shippingFeeHelp')}
                />
                <TextField
                  size="small"
                  label={tw('freeShippingThreshold')}
                  value={values.umbralEnvioGratis}
                  onChange={(event) => updateField('umbralEnvioGratis', event.target.value)}
                  disabled={disabled}
                  helperText={tw('freeShippingThresholdHelp')}
                />
                <FormControlLabel
                  control={
                    <Switch
                      checked={values.habilitarRecogida}
                      onChange={(event) => updateField('habilitarRecogida', event.target.checked)}
                      disabled={disabled}
                    />
                  }
                  label={tw('enablePickup')}
                />
                <Typography variant="caption" color="text.secondary">
                  {tw('enablePickupHelp')}
                </Typography>
              </Stack>
            </CardContent>
          </Card>

          <Card variant="outlined">
            <CardHeader title={tw('contactSettingsTitle')} />
            <CardContent sx={{ pt: 0 }}>
              <Stack spacing={2}>
                <TextField
                  size="small"
                  type="email"
                  label={tw('contactEmail')}
                  value={values.contactoEmail}
                  onChange={(event) => updateField('contactoEmail', event.target.value)}
                  disabled={disabled}
                />
                <TextField
                  size="small"
                  label={tw('whatsAppNumber')}
                  value={values.whatsApp}
                  onChange={(event) => updateField('whatsApp', event.target.value)}
                  disabled={disabled}
                  inputProps={{ maxLength: 30 }}
                  helperText={tw('whatsAppHelp')}
                />
                <TextField
                  size="small"
                  label={tw('phoneNumber')}
                  value={values.telefono}
                  onChange={(event) => updateField('telefono', event.target.value)}
                  disabled={disabled}
                  inputProps={{ maxLength: 30 }}
                />
              </Stack>
            </CardContent>
          </Card>

          <Card variant="outlined">
            <CardHeader title={tw('socialSettingsTitle')} />
            <CardContent sx={{ pt: 0 }}>
              <Stack spacing={2}>
                <TextField
                  size="small"
                  label={tw('instagramUrl')}
                  value={values.instagramUrl}
                  onChange={(event) => updateField('instagramUrl', event.target.value)}
                  disabled={disabled}
                  placeholder="https://instagram.com/..."
                />
                <TextField
                  size="small"
                  label={tw('facebookUrl')}
                  value={values.facebookUrl}
                  onChange={(event) => updateField('facebookUrl', event.target.value)}
                  disabled={disabled}
                  placeholder="https://facebook.com/..."
                />
                <TextField
                  size="small"
                  label={tw('tikTokUrl')}
                  value={values.tikTokUrl}
                  onChange={(event) => updateField('tikTokUrl', event.target.value)}
                  disabled={disabled}
                  placeholder="https://tiktok.com/@..."
                />
                <Typography variant="caption" color="text.secondary">
                  {tw('urlHelp')}
                </Typography>
              </Stack>
            </CardContent>
          </Card>

          <Card variant="outlined">
            <CardHeader title={tw('seoSettingsTitle')} />
            <CardContent sx={{ pt: 0 }}>
              <Stack spacing={2}>
                <TextField
                  size="small"
                  label={tw('seoTitle')}
                  value={values.seoTituloGlobal}
                  onChange={(event) => updateField('seoTituloGlobal', event.target.value)}
                  disabled={disabled}
                  inputProps={{ maxLength: 200 }}
                  helperText={tw('seoGlobalHelp')}
                />
                <TextField
                  size="small"
                  label={tw('seoDescription')}
                  value={values.seoDescripcionGlobal}
                  onChange={(event) => updateField('seoDescripcionGlobal', event.target.value)}
                  disabled={disabled}
                  multiline
                  minRows={3}
                  inputProps={{ maxLength: 400 }}
                />
              </Stack>
            </CardContent>
          </Card>

          <Box sx={{ gridColumn: { xs: 'auto', lg: '1 / -1' } }}>
            <Card variant="outlined">
              <CardHeader title={tw('legalSettingsTitle')} />
              <CardContent sx={{ pt: 0 }}>
                <Stack spacing={2}>
                  <TextField
                    size="small"
                    label={tw('privacyText')}
                    value={values.textoLegalPrivacidad}
                    onChange={(event) => updateField('textoLegalPrivacidad', event.target.value)}
                    disabled={disabled}
                    multiline
                    minRows={5}
                    helperText={tw('legalTextHelp')}
                  />
                  <TextField
                    size="small"
                    label={tw('termsText')}
                    value={values.textoLegalTerminos}
                    onChange={(event) => updateField('textoLegalTerminos', event.target.value)}
                    disabled={disabled}
                    multiline
                    minRows={5}
                  />
                  <TextField
                    size="small"
                    label={tw('shippingText')}
                    value={values.textoLegalEnvios}
                    onChange={(event) => updateField('textoLegalEnvios', event.target.value)}
                    disabled={disabled}
                    multiline
                    minRows={5}
                  />
                </Stack>
              </CardContent>
            </Card>
          </Box>
        </Box>
      ) : null}

      <Box>
        <Button variant="contained" onClick={() => void save()} disabled={disabled}>
          {saving ? tw('saving') : tw('save')}
        </Button>
      </Box>
    </Stack>
  );
}
