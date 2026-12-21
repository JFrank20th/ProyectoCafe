'use client';

import { useEffect, useMemo, useState } from 'react';

import { PermissionMatrix } from '@/components/admin/permission-matrix';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { apiFetch } from '@/lib/api/client';
import { normalizeRoleName } from '@/lib/auth/roles';
import {
  buildAccessPayload,
  buildInheritedPermissions,
  buildInvitationPayload,
  clearAccessAdjustments,
  computeEffectivePermissions,
  derivePermissionCellStates,
  derivePermissionExceptions,
  normalizePermissionExceptions,
  USER_EMAIL_MAX_LENGTH,
  USER_NAME_MAX_LENGTH,
  type CreateUserInvitationResponse,
  type UserAccessDto,
  type UserAccessOptions,
  type UserAccessRoleOption,
} from '@/lib/admin/user-access';
import { formatDateTime, type UsuarioListItem } from '@/lib/admin/users';
import { buildRegisterInvitationRoute } from '@/lib/routes';
import type { PermissionCatalogItem, PermissionSelection } from '@/lib/admin/roles';

import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Checkbox from '@mui/material/Checkbox';
import Chip from '@mui/material/Chip';
import Dialog from '@mui/material/Dialog';
import DialogActions from '@mui/material/DialogActions';
import DialogContent from '@mui/material/DialogContent';
import DialogTitle from '@mui/material/DialogTitle';
import FormControlLabel from '@mui/material/FormControlLabel';
import Step from '@mui/material/Step';
import StepLabel from '@mui/material/StepLabel';
import Stepper from '@mui/material/Stepper';
import Stack from '@mui/material/Stack';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';

export type UserAccessWizardMode = 'invite' | 'activate' | 'edit';

type AccountFieldError = 'required' | 'invalid' | 'maxLength';

type AccountErrors = {
  email?: AccountFieldError;
  name?: AccountFieldError;
};

const EMPTY_ROLES: UserAccessRoleOption[] = [];
const EMPTY_CATALOG: PermissionCatalogItem[] = [];

const STEPS_BY_MODE: Record<UserAccessWizardMode, readonly ('account' | 'roles' | 'summary')[]> = {
  invite: ['account', 'roles', 'summary'],
  activate: ['account', 'roles', 'summary'],
  edit: ['roles', 'summary'],
};

export type UserAccessWizardProps = {
  open: boolean;
  mode: UserAccessWizardMode;
  user: UsuarioListItem | null;
  options: UserAccessOptions | null;
  optionsLoading: boolean;
  optionsError: string | null;
  onClose: () => void;
  onSaved: () => void | Promise<void>;
};

export function UserAccessWizard({
  open,
  mode,
  user,
  options,
  optionsLoading,
  optionsError,
  onClose,
  onSaved,
}: UserAccessWizardProps) {
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const tp = useTranslations('pages');
  const ta = useTranslations('admin');
  const locale = useLocale();

  const [step, setStep] = useState(0);
  const [initializing, setInitializing] = useState(false);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [saveError, setSaveError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);

  const [email, setEmail] = useState('');
  const [name, setName] = useState('');
  const [accountErrors, setAccountErrors] = useState<AccountErrors>({});

  const [selectedRoles, setSelectedRoles] = useState<string[]>([]);
  const [desiredEffective, setDesiredEffective] = useState<PermissionSelection>({});
  const [adjusting, setAdjusting] = useState(false);

  const [createdInvitation, setCreatedInvitation] =
    useState<CreateUserInvitationResponse | null>(null);
  const [linkCopied, setLinkCopied] = useState(false);
  const [copyError, setCopyError] = useState(false);
  const [copying, setCopying] = useState(false);

  const steps = STEPS_BY_MODE[mode];

  useEffect(() => {
    if (!open) return;

    let cancelled = false;

    setStep(0);
    setLoadError(null);
    setSaveError(null);
    setSaving(false);
    setEmail('');
    setName('');
    setAccountErrors({});
    setSelectedRoles([]);
    setDesiredEffective({});
    setAdjusting(false);
    setCreatedInvitation(null);
    setLinkCopied(false);
    setCopyError(false);
    setCopying(false);
    setInitializing(true);

    if (optionsLoading || !options) {
      if (!optionsLoading && !options) {
        setInitializing(false);
      }
      return;
    }

    async function initialize() {
      try {
        let access: UserAccessDto | null = null;

        if (mode !== 'invite' && user) {
          access = await apiFetch<UserAccessDto>(
            `/api/v1/admin/users/${user.usuarioId}/access`,
            { cache: 'reload' },
          );
        }

        if (cancelled) return;

        if (mode === 'invite' || !access) {
          setSelectedRoles([]);
          setDesiredEffective({});
          return;
        }

        const roles = access.roles ?? [];
        const inherited = buildInheritedPermissions(options?.roles ?? [], roles);
        const effective = computeEffectivePermissions(
          inherited,
          normalizePermissionExceptions(access.excepciones ?? []),
        );

        setSelectedRoles(roles);
        setDesiredEffective(effective);
      } catch (e) {
        if (!cancelled) {
          setLoadError(
            e instanceof Error ? e.message : tp('errorLoadingUserAccess'),
          );
        }
      } finally {
        if (!cancelled) {
          setInitializing(false);
        }
      }
    }

    void initialize();

    return () => {
      cancelled = true;
    };
  }, [open, mode, user, options, optionsLoading, tp]);

  const roleOptions = options?.roles ?? EMPTY_ROLES;
  const catalog = options?.catalogo ?? EMPTY_CATALOG;

  const inherited = useMemo(
    () => buildInheritedPermissions(roleOptions, selectedRoles),
    [roleOptions, selectedRoles],
  );

  const exceptions = useMemo(
    () => derivePermissionExceptions(inherited, desiredEffective),
    [inherited, desiredEffective],
  );

  const cellStates = useMemo(
    () => derivePermissionCellStates(inherited, desiredEffective),
    [inherited, desiredEffective],
  );

  const contentReady =
    Boolean(options) &&
    !optionsLoading &&
    !optionsError &&
    !loadError &&
    !initializing;

  const titleKey =
    mode === 'invite'
      ? 'wizardTitleInvite'
      : mode === 'activate'
        ? 'wizardTitleActivate'
        : 'wizardTitleEdit';

  const saveLabel =
    mode === 'invite'
      ? ta('wizardCreateInvitation')
      : mode === 'activate'
        ? ta('wizardActivateUser')
        : ta('wizardSaveAccess');

  const invitationLink = createdInvitation
    ? `${window.location.origin}${buildRegisterInvitationRoute(createdInvitation.token)}`
    : '';

  const selectedRolesSummary =
    selectedRoles.length > 0 ? selectedRoles.join(', ') : ta('wizardNoneSelected');

  function stepLabel(kind: 'account' | 'roles' | 'summary') {
    if (kind === 'account') return ta('wizardStepAccount');
    if (kind === 'roles') return ta('wizardStepRoles');
    return ta('wizardStepSummary');
  }

  function validateAccount(): boolean {
    const errors: AccountErrors = {};
    const trimmedEmail = email.trim();
    const trimmedName = name.trim();

    if (!trimmedEmail) {
      errors.email = 'required';
    } else if (trimmedEmail.length > USER_EMAIL_MAX_LENGTH) {
      errors.email = 'maxLength';
    } else if (!trimmedEmail.includes('@')) {
      errors.email = 'invalid';
    }

    if (!trimmedName) {
      errors.name = 'required';
    } else if (trimmedName.length > USER_NAME_MAX_LENGTH) {
      errors.name = 'maxLength';
    }

    setAccountErrors(errors);
    return !errors.email && !errors.name;
  }

  function emailHelperText(error?: AccountFieldError) {
    if (error === 'required') return ta('wizardEmailRequired');
    if (error === 'invalid') return ta('wizardEmailInvalid');
    if (error === 'maxLength') {
      return ta('wizardEmailTooLong', { max: USER_EMAIL_MAX_LENGTH });
    }
    return undefined;
  }

  function nameHelperText(error?: AccountFieldError) {
    if (error === 'required') return ta('wizardNameRequired');
    if (error === 'maxLength') {
      return ta('wizardNameTooLong', { max: USER_NAME_MAX_LENGTH });
    }
    return undefined;
  }

  function toggleRole(roleName: string) {
    const key = normalizeRoleName(roleName);
    const alreadySelected = selectedRoles.some(
      (selected) => normalizeRoleName(selected) === key,
    );

    const nextRoles = alreadySelected
      ? selectedRoles.filter((selected) => normalizeRoleName(selected) !== key)
      : [...selectedRoles, roleName];

    const preservedExceptions = derivePermissionExceptions(inherited, desiredEffective);
    const nextInherited = buildInheritedPermissions(roleOptions, nextRoles);

    setSelectedRoles(nextRoles);
    setDesiredEffective(computeEffectivePermissions(nextInherited, preservedExceptions));
  }

  function handleNext() {
    if (saving) return;
    if (mode === 'invite' && step === 0 && !validateAccount()) {
      return;
    }
    setAdjusting(false);
    setStep((current) => Math.min(current + 1, steps.length - 1));
  }

  function handleBack() {
    if (saving) return;
    setAdjusting(false);
    setStep((current) => Math.max(current - 1, 0));
  }

  async function handleSave() {
    if (!options || saving) return;

    if (mode === 'invite' && !validateAccount()) {
      setStep(0);
      return;
    }

    setSaving(true);
    setSaveError(null);

    try {
      if (mode === 'invite') {
        const payload = buildInvitationPayload({
          email,
          name,
          roles: selectedRoles,
          inherited,
          desiredEffective,
        });

        const created = await apiFetch<CreateUserInvitationResponse>(
          '/api/v1/admin/users/invitations',
          {
            method: 'POST',
            body: JSON.stringify(payload),
          },
        );

        setCreatedInvitation(created);
        setLinkCopied(false);
        setCopyError(false);
        await onSaved();
      } else if (mode === 'activate' && user) {
        const payload = buildAccessPayload(selectedRoles, inherited, desiredEffective);

        await apiFetch<void>(
          `/api/v1/admin/users/${user.usuarioId}/activate-with-access`,
          {
            method: 'POST',
            body: JSON.stringify(payload),
          },
        );

        await onSaved();
        onClose();
      } else if (mode === 'edit' && user) {
        const payload = buildAccessPayload(selectedRoles, inherited, desiredEffective);

        await apiFetch<void>(`/api/v1/admin/users/${user.usuarioId}/access`, {
          method: 'PUT',
          body: JSON.stringify(payload),
        });

        await onSaved();
        onClose();
      }
    } catch (e) {
      setSaveError(
        e instanceof Error
          ? e.message
          : tp(
              mode === 'invite'
                ? 'errorCreatingUserInvitation'
                : 'errorSavingUserAccess',
            ),
      );
    } finally {
      setSaving(false);
    }
  }

  async function copyInvitationLink() {
    if (!invitationLink || copying) return;

    setCopying(true);
    setCopyError(false);
    setLinkCopied(false);

    try {
      if (navigator.clipboard?.writeText) {
        await navigator.clipboard.writeText(invitationLink);
      } else {
        const textarea = document.createElement('textarea');
        textarea.value = invitationLink;
        textarea.style.position = 'fixed';
        textarea.style.opacity = '0';
        document.body.appendChild(textarea);
        textarea.select();
        const copied = document.execCommand('copy');
        document.body.removeChild(textarea);
        if (!copied) throw new Error('copy failed');
      }
      setLinkCopied(true);
    } catch {
      setCopyError(true);
    } finally {
      setCopying(false);
    }
  }

  function handleCloseWizard() {
    if (saving) return;
    onClose();
  }

  function renderAccountStep() {
    if (mode === 'activate') {
      return (
        <Stack spacing={2}>
          <Alert severity="info">{ta('wizardAccountHint')}</Alert>
          <TextField
            label={tf('email')}
            value={user?.email ?? ''}
            fullWidth
            slotProps={{ htmlInput: { readOnly: true } }}
          />
          <TextField
            label={tf('name')}
            value={user?.name ?? ''}
            fullWidth
            slotProps={{ htmlInput: { readOnly: true } }}
          />
        </Stack>
      );
    }

    return (
      <Stack spacing={2}>
        <Typography variant="body2" color="text.secondary">
          {ta('wizardInviteAccountHint')}
        </Typography>
        <TextField
          label={tf('email')}
          value={email}
          onChange={(event) => {
            setEmail(event.target.value);
            if (accountErrors.email) {
              setAccountErrors((previous) => ({ ...previous, email: undefined }));
            }
          }}
          error={Boolean(accountErrors.email)}
          helperText={emailHelperText(accountErrors.email)}
          autoComplete="email"
          fullWidth
          autoFocus
          slotProps={{ htmlInput: { maxLength: USER_EMAIL_MAX_LENGTH } }}
        />
        <TextField
          label={tf('name')}
          value={name}
          onChange={(event) => {
            setName(event.target.value);
            if (accountErrors.name) {
              setAccountErrors((previous) => ({ ...previous, name: undefined }));
            }
          }}
          error={Boolean(accountErrors.name)}
          helperText={nameHelperText(accountErrors.name)}
          autoComplete="name"
          fullWidth
          slotProps={{ htmlInput: { maxLength: USER_NAME_MAX_LENGTH } }}
        />
      </Stack>
    );
  }

  function renderRolesStep() {
    return (
      <Stack spacing={2}>
        <Typography variant="subtitle1">{ta('wizardRolesTitle')}</Typography>
        <Typography variant="body2" color="text.secondary">
          {ta('wizardRolesDescription')}
        </Typography>
        <Alert severity="info">
          {ta('wizardSelectedRoles', { roles: selectedRolesSummary })}
        </Alert>

        {roleOptions.length === 0 ? (
          <Alert severity="warning">{ta('wizardNoRolesAvailable')}</Alert>
        ) : (
          <Stack spacing={1}>
            {roleOptions.map((role) => {
              const checked = selectedRoles.some(
                (selected) => normalizeRoleName(selected) === normalizeRoleName(role.nombre),
              );

              return (
                <Box
                  key={`${role.rolId}-${role.nombre}`}
                  sx={{ border: 1, borderColor: 'divider', borderRadius: 1, p: 1.5 }}
                >
                  <FormControlLabel
                    sx={{ alignItems: 'flex-start', m: 0, width: '100%' }}
                    control={
                      <Checkbox
                        checked={checked}
                        onChange={() => toggleRole(role.nombre)}
                      />
                    }
                    label={
                      <Stack spacing={0.25} sx={{ pt: 0.5 }}>
                        <Typography variant="body2" fontWeight={600}>
                          {role.nombre}
                        </Typography>
                        <Typography variant="body2" color="text.secondary">
                          {role.descripcion?.trim() || ta('wizardNoRoleDescription')}
                        </Typography>
                        <Typography variant="caption" color="text.secondary">
                          {ta('wizardRolePermissions', {
                            count: role.permisos?.length ?? 0,
                          })}
                        </Typography>
                      </Stack>
                    }
                  />
                </Box>
              );
            })}
          </Stack>
        )}
      </Stack>
    );
  }

  function renderSummaryStep() {
    return (
      <Stack spacing={2}>
        <Stack spacing={1}>
          <Typography variant="subtitle1">{ta('wizardSummaryRolesTitle')}</Typography>
          <Stack direction="row" spacing={0.5} flexWrap="wrap" useFlexGap>
            {selectedRoles.length > 0 ? (
              selectedRoles.map((role) => (
                <Chip key={role} label={role} size="small" variant="outlined" />
              ))
            ) : (
              <Typography variant="body2" color="text.secondary">
                {ta('wizardNoRolesSelected')}
              </Typography>
            )}
          </Stack>
        </Stack>

        <Stack
          direction={{ xs: 'column', md: 'row' }}
          spacing={1}
          justifyContent="space-between"
          alignItems={{ xs: 'stretch', md: 'center' }}
        >
          <Stack spacing={0.5}>
            <Typography variant="subtitle1">{ta('wizardAccessPreviewTitle')}</Typography>
            <Typography variant="body2" color="text.secondary">
              {adjusting
                ? ta('wizardAdjustingHint')
                : ta('wizardAccessPreviewDescription')}
            </Typography>
          </Stack>
          <Stack direction="row" spacing={1} flexWrap="wrap" useFlexGap>
            {adjusting ? (
              <>
                <Button
                  variant="outlined"
                  size="small"
                  onClick={() => setDesiredEffective(clearAccessAdjustments(inherited))}
                  disabled={saving || exceptions.length === 0}
                >
                  {ta('clearAdjustments')}
                </Button>
                <Button
                  variant="contained"
                  size="small"
                  onClick={() => setAdjusting(false)}
                  disabled={saving}
                >
                  {ta('doneAdjusting')}
                </Button>
              </>
            ) : (
              <Button
                variant="outlined"
                size="small"
                onClick={() => setAdjusting(true)}
                disabled={saving}
              >
                {ta('adjustPermissions')}
              </Button>
            )}
          </Stack>
        </Stack>

        <Stack direction="row" spacing={1} flexWrap="wrap" useFlexGap alignItems="center">
          <Chip size="small" variant="outlined" label={ta('cellInherited')} />
          <Chip size="small" variant="outlined" color="success" label={ta('cellGranted')} />
          <Chip size="small" variant="outlined" color="error" label={ta('cellRevoked')} />
          <Chip size="small" variant="outlined" label={ta('cellNoAccess')} />
          <Typography variant="body2" color="text.secondary">
            {ta('wizardAdjustmentsCount', { count: exceptions.length })}
          </Typography>
        </Stack>

        <PermissionMatrix
          catalog={catalog}
          selected={desiredEffective}
          onChange={setDesiredEffective}
          readOnly={!adjusting}
          cellStates={cellStates}
        />
      </Stack>
    );
  }

  function renderStepContent() {
    if (optionsError) {
      return <Alert severity="error">{optionsError}</Alert>;
    }
    if (loadError) {
      return <Alert severity="error">{loadError}</Alert>;
    }
    if (optionsLoading || initializing) {
      return (
        <Typography variant="body2" color="text.secondary">
          {tc('loading')}
        </Typography>
      );
    }

    const currentStep = steps[step] ?? 'summary';
    if (currentStep === 'account') return renderAccountStep();
    if (currentStep === 'roles') return renderRolesStep();
    return renderSummaryStep();
  }

  return (
    <>
      <Dialog
        open={open && !createdInvitation}
        onClose={handleCloseWizard}
        fullWidth
        maxWidth="lg"
      >
        <DialogTitle>
          {user && mode !== 'invite'
            ? `${ta(titleKey)} — ${user.email}`
            : ta(titleKey)}
        </DialogTitle>
        <DialogContent dividers>
          <Stack spacing={2} sx={{ pt: 1 }}>
            {saveError ? <Alert severity="error">{saveError}</Alert> : null}

            {contentReady ? (
              <Stepper activeStep={step} alternativeLabel>
                {steps.map((kind) => (
                  <Step key={kind}>
                    <StepLabel>{stepLabel(kind)}</StepLabel>
                  </Step>
                ))}
              </Stepper>
            ) : null}

            {renderStepContent()}
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={handleCloseWizard} disabled={saving}>
            {tc('cancel')}
          </Button>
          {contentReady ? (
            <>
              {step > 0 ? (
                <Button onClick={handleBack} disabled={saving}>
                  {ta('wizardBack')}
                </Button>
              ) : null}
              {step < steps.length - 1 ? (
                <Button
                  onClick={handleNext}
                  variant="contained"
                  disabled={saving}
                >
                  {tc('next')}
                </Button>
              ) : (
                <Button
                  onClick={() => void handleSave()}
                  variant="contained"
                  disabled={saving}
                >
                  {saving ? tc('loading') : saveLabel}
                </Button>
              )}
            </>
          ) : null}
        </DialogActions>
      </Dialog>

      <Dialog
        open={open && Boolean(createdInvitation)}
        onClose={() => {
          if (!saving) onClose();
        }}
        fullWidth
        maxWidth="sm"
      >
        <DialogTitle>{ta('invitationCreatedTitle')}</DialogTitle>
        <DialogContent dividers>
          <Stack spacing={2} sx={{ pt: 1 }}>
            <Alert severity="warning">{ta('invitationLinkWarning')}</Alert>
            <Typography variant="body2">
              {ta('invitationCreatedBody', {
                email: createdInvitation?.email ?? '',
              })}
            </Typography>
            <TextField
              label={ta('invitationLinkLabel')}
              value={invitationLink}
              fullWidth
              slotProps={{ htmlInput: { readOnly: true } }}
            />
            {createdInvitation ? (
              <Typography variant="caption" color="text.secondary">
                {ta('invitationExpiresAt', {
                  date: formatDateTime(locale, createdInvitation.expiraEn),
                })}
              </Typography>
            ) : null}
            {linkCopied ? (
              <Alert severity="success">{ta('linkCopied')}</Alert>
            ) : null}
            {copyError ? <Alert severity="error">{ta('copyLinkError')}</Alert> : null}
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button
            onClick={() => void copyInvitationLink()}
            variant="outlined"
            disabled={copying || saving || !invitationLink}
          >
            {linkCopied ? ta('linkCopied') : ta('copyLink')}
          </Button>
          <Button
            onClick={onClose}
            variant="contained"
            disabled={saving}
          >
            {tc('close')}
          </Button>
        </DialogActions>
      </Dialog>
    </>
  );
}

export default UserAccessWizard;
