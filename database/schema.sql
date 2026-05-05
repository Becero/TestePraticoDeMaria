create table cliente (
    id serial primary key,
    nome varchar(150) not null,
    documento varchar(30) not null,
    tipo integer not null check (tipo in (1, 2)),
    email varchar(150) null,
    telefone varchar(30) null,
    data_cadastro timestamp not null default now(),
    ativo boolean not null default true,
    constraint uq_cliente_documento unique (documento)
);

create table servico (
    id serial primary key,
    nome varchar(150) not null,
    valor_base numeric(14,2) not null check (valor_base > 0),
    percentual_imposto numeric(8,2) not null check (percentual_imposto >= 0 and percentual_imposto <= 100),
    ativo boolean not null default true
);

create table ordem_servico (
    id serial primary key,
    cliente_id integer not null references cliente(id) on delete restrict,
    data_abertura timestamp not null,
    data_conclusao timestamp null,
    status integer not null check (status in (1, 2, 3, 4)),
    observacao text null,
    valor_total numeric(14,2) not null default 0 check (valor_total >= 0),
    versao integer not null default 1
);

create table ordem_servico_item (
    id serial primary key,
    ordem_servico_id integer not null references ordem_servico(id) on delete cascade,
    servico_id integer not null references servico(id) on delete restrict,
    quantidade numeric(14,2) not null check (quantidade > 0),
    valor_unitario numeric(14,2) not null check (valor_unitario > 0),
    percentual_imposto_aplicado numeric(8,2) not null check (percentual_imposto_aplicado >= 0 and percentual_imposto_aplicado <= 100),
    valor_total_item numeric(14,2) not null check (valor_total_item >= 0)
);

create table ordem_servico_historico (
    id serial primary key,
    ordem_servico_id integer not null references ordem_servico(id) on delete cascade,
    status_anterior integer not null check (status_anterior in (1, 2, 3, 4)),
    status_novo integer not null check (status_novo in (1, 2, 3, 4)),
    data_hora timestamp not null default now(),
    usuario varchar(100) not null
);

create table auditoria (
    id serial primary key,
    entidade varchar(80) not null,
    id_registro integer not null,
    operacao varchar(10) not null check (operacao in ('INSERT', 'UPDATE', 'DELETE')),
    data_hora timestamp not null default now(),
    usuario varchar(100) not null,
    snapshot_json jsonb not null
);

create index ix_cliente_documento on cliente (documento);
create index ix_ordem_servico_data_abertura on ordem_servico (data_abertura);
create index ix_ordem_servico_status on ordem_servico (status);
create index ix_ordem_servico_cliente_id on ordem_servico (cliente_id);
create index ix_cliente_ativos on cliente (nome) where ativo = true;
create index ix_servico_ativos on servico (nome) where ativo = true;

comment on table auditoria is 'Snapshot JSON de alteracoes em status, itens e valor total.';
