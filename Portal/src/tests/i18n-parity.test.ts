import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import test from 'node:test';

import {
  PERMISSION_ACTION_LABEL_KEYS,
  PERMISSION_AREA_LABEL_KEYS,
  PERMISSION_MODULE_LABEL_KEYS,
  PERMISSION_PRESET_LABEL_KEYS,
} from '@/lib/admin/roles';

type Messages = Record<string, Record<string, string> | unknown>;

const locales = ['es', 'en', 'fr', 'pt'] as const;

function loadMessages(locale: string): Messages {
  return JSON.parse(
    readFileSync(join(process.cwd(), 'messages', `${locale}.json`), 'utf8'),
  ) as Messages;
}

function sortedKeys(value: unknown): string[] {
  if (!value || typeof value !== 'object' || Array.isArray(value)) return [];
  return Object.keys(value as Record<string, unknown>).sort();
}

test('todos los idiomas declaran los mismos namespaces', () => {
  const reference = loadMessages('es');
  const referenceNamespaces = sortedKeys(reference);

  for (const locale of locales) {
    assert.deepEqual(sortedKeys(loadMessages(locale)), referenceNamespaces, locale);
  }
});

test('cada namespace mantiene exactamente las mismas claves en es/en/fr/pt', () => {
  const reference = loadMessages('es');

  for (const namespace of sortedKeys(reference)) {
    const expected = sortedKeys(reference[namespace]);

    for (const locale of locales) {
      assert.deepEqual(
        sortedKeys(loadMessages(locale)[namespace]),
        expected,
        `${locale}.${namespace}`,
      );
    }
  }
});

test('costos y las claves nuevas de ventas existen en los cuatro idiomas', () => {
  for (const locale of locales) {
    const messages = loadMessages(locale);
    assert.ok(messages.costos, locale);
    assert.ok(messages.sales, locale);

    for (const key of [
      'tabResumen',
      'tabLotes',
      'tabConfiguracion',
      'noPermission',
      'rawMaterialAutomatic',
      'additionalExpenses',
    ]) {
      assert.ok(
        (messages.costos as Record<string, string>)[key],
        `${locale}.costos.${key}`,
      );
    }

    for (const removedKey of [
      'conceptosTitle',
      'tarifasTitle',
      'parametrosTitle',
      'subTabCostos',
      'plantillaButton',
      'calcularEstimado',
    ]) {
      assert.equal(
        (messages.costos as Record<string, string>)[removedKey],
        undefined,
        `${locale}.costos.${removedKey} debe estar retirada`,
      );
    }

    for (const key of [
      'vendedorOptional',
      'noVendedor',
      'commissionPreviewTitle',
      'commissionPreviewRequiresCost',
      'noInventoryForSale',
    ]) {
      assert.ok(
        (messages.sales as Record<string, string>)[key],
        `${locale}.sales.${key}`,
      );
    }

    for (const key of [
      'deleteCompraSectionTitle',
      'deleteCompraAction',
      'deleteCompraTitle',
      'deleteCompraWarning',
      'deleteBlockedGeneric',
      'deleteBlockedCosts',
      'deleteBlockedAssociatedRoastLot',
      'editCompraSectionTitle',
      'editCompraAction',
      'editCompraTitle',
      'editBlockedAssociatedRoastLot',
      'adjustRawMaterialAction',
      'adjustRawMaterialTitle',
      'adjustBlockedAssociatedRoastLot',
    ]) {
      assert.ok(
        (messages.compras as Record<string, string>)[key],
        `${locale}.compras.${key}`,
      );
    }

    for (const removedKey of [
      'deleteBlockedDrying',
      'deleteBlockedLots',
      'deleteBlockedMovements',
      'deleteBlockedConsumedBalance',
    ]) {
      assert.equal(
        (messages.compras as Record<string, string>)[removedKey],
        undefined,
        `${locale}.compras.${removedKey} debe estar retirada`,
      );
    }
  }
});

test('roles, matriz de permisos y duplicado tienen textos en los cuatro idiomas', () => {
  const mappedKeys = [
    ...Object.values(PERMISSION_ACTION_LABEL_KEYS),
    ...Object.values(PERMISSION_AREA_LABEL_KEYS),
    ...Object.values(PERMISSION_MODULE_LABEL_KEYS),
    ...Object.values(PERMISSION_PRESET_LABEL_KEYS),
  ];
  const adminKeys = [
    'roleBaseChip',
    'viewPermissions',
    'duplicate',
    'duplicateRoleTitle',
    'duplicateSuccess',
    'activeUsers',
    'predefinedRoleReadOnly',
    'impactConfirmTitle',
    'impactConfirmBody',
    'unsavedChangesTitle',
    'unsavedChangesBody',
    'discardChanges',
    'keepEditing',
    'permissionsMatrixTotal',
    'areaPermissionsCount',
    'searchModules',
    'selectAllVisible',
    'clearAllVisible',
    'noModulesFound',
    'moduleColumn',
    'presetLabel',
    'presetCustom',
    'actionOtras',
    'cellInherited',
    'cellGranted',
    'cellRevoked',
    'cellNoAccess',
    'newUser',
    'invitationsTitle',
    'invitationsEmpty',
    'invitationExpiresColumn',
    'cancelInvitation',
    'confirmCancelInvitationTitle',
    'confirmCancelInvitationBody',
    'accessColumn',
    'adjustmentsBadge',
    'activateWithAccess',
    'editAccess',
    'wizardTitleInvite',
    'wizardTitleActivate',
    'wizardTitleEdit',
    'wizardStepAccount',
    'wizardStepRoles',
    'wizardStepSummary',
    'wizardCreateInvitation',
    'wizardActivateUser',
    'wizardSaveAccess',
    'wizardNoneSelected',
    'wizardEmailRequired',
    'wizardEmailInvalid',
    'wizardEmailTooLong',
    'wizardNameRequired',
    'wizardNameTooLong',
    'wizardAccountHint',
    'wizardInviteAccountHint',
    'wizardRolesTitle',
    'wizardRolesDescription',
    'wizardSelectedRoles',
    'wizardNoRolesAvailable',
    'wizardNoRoleDescription',
    'wizardRolePermissions',
    'wizardSummaryRolesTitle',
    'wizardNoRolesSelected',
    'wizardAccessPreviewTitle',
    'wizardAccessPreviewDescription',
    'wizardAdjustingHint',
    'clearAdjustments',
    'doneAdjusting',
    'adjustPermissions',
    'wizardAdjustmentsCount',
    'wizardBack',
    'invitationCreatedTitle',
    'invitationLinkWarning',
    'invitationCreatedBody',
    'invitationLinkLabel',
    'invitationExpiresAt',
    'linkCopied',
    'copyLinkError',
    'copyLink',
    'reviewSummaryTitle',
    'reviewActiveUsers',
    'reviewActiveRoles',
    'reviewUsersWithoutRole',
    'reviewRolesWithoutUsers',
    'reviewUsersWithAdjustments',
    'reviewPredefinedRoles',
    'reviewUsersWithoutRoleTitle',
    'reviewUsersWithoutRoleEmpty',
    'reviewRolesWithoutUsersTitle',
    'reviewRolesWithoutUsersEmpty',
    'reviewNewPermissionsTitle',
    'reviewNewPermissionsAlert',
    'reviewNewPermissionsEmpty',
    'reviewMarkReviewed',
    'reviewMarkedReviewed',
    'reviewRecentChangesTitle',
    'reviewRecentChangesEmpty',
    'reviewActorSystem',
    'reviewPermissionColumn',
    'reviewDetectedAtColumn',
    'reviewPredefinedColumn',
    'reviewDateColumn',
    'reviewActorColumn',
    'reviewActionColumn',
    'reviewEntityColumn',
    'reviewSummaryColumn',
  ];
  const authKeys = [
    'invitationTitle',
    'invitationSubtitle',
    'invitationLoading',
    'invitationInvalidTitle',
    'invitationInvalidBody',
    'invitationGoToRegister',
    'invitationAccept',
    'invitationAccepting',
    'invitationAcceptError',
    'invitationAcceptSuccess',
    'invitationGoToLogin',
  ];
  const pagesKeys = [
    'errorLoadingInvitations',
    'errorCancellingInvitation',
    'errorLoadingUserAccess',
    'errorSavingUserAccess',
    'errorCreatingUserInvitation',
    'errorLoadingAccessReview',
    'errorReviewingCatalog',
  ];

  for (const locale of locales) {
    const messages = loadMessages(locale);
    const admin = messages.admin as Record<string, string>;
    const auth = messages.auth as Record<string, string>;
    const pages = messages.pages as Record<string, string>;
    const navigation = messages.navigation as Record<string, string>;

    assert.ok(navigation.revisionAccesos, `${locale}.navigation.revisionAccesos`);

    for (const key of [...mappedKeys, ...adminKeys]) {
      assert.ok(admin[key], `${locale}.admin.${key}`);
    }
    for (const key of authKeys) {
      assert.ok(auth[key], `${locale}.auth.${key}`);
    }
    for (const key of pagesKeys) {
      assert.ok(pages[key], `${locale}.pages.${key}`);
    }
    assert.ok(pages.errorDuplicatingRole, `${locale}.pages.errorDuplicatingRole`);
  }
});
