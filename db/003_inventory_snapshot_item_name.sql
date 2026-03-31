begin;

alter table if exists public.inventory_snapshot
    add column if not exists item_name text null;

create or replace function public.pg_inventory_manual_adjust(
    p_request_id text,
    p_base_date date,
    p_wh_cd text,
    p_item_code text,
    p_item_name text default null,
    p_delta_qty numeric,
    p_worker text,
    p_expected_version integer default null,
    p_reason text default null,
    p_note text default null,
    p_client_id text default null,
    p_adjustment_type text default 'ManualSaleDeduct'
)
returns table(
    ok boolean,
    duplicated boolean,
    snapshot_id text,
    qty numeric,
    version integer
)
language plpgsql
as $$
declare
    v_exists boolean;
    v_qty numeric;
    v_ver integer;
    v_before_qty numeric;
begin
    if p_request_id is null or length(trim(p_request_id)) = 0 then
        raise exception 'request_id is required';
    end if;

    if p_wh_cd is null or length(trim(p_wh_cd)) = 0 then
        raise exception 'wh_cd is required';
    end if;

    if p_item_code is null or length(trim(p_item_code)) = 0 then
        raise exception 'item_code is required';
    end if;

    if p_worker is null or length(trim(p_worker)) = 0 then
        raise exception 'worker is required';
    end if;

    if p_delta_qty = 0 then
        raise exception 'delta_qty must not be 0';
    end if;

    if p_adjustment_type is null or length(trim(p_adjustment_type)) = 0 then
        raise exception 'adjustment_type is required';
    end if;

    select exists(
        select 1
          from public.manual_inventory_adjustment
         where request_id = p_request_id
    ) into v_exists;

    if v_exists then
        select s.qty, s.version
          into v_qty, v_ver
          from public.inventory_snapshot s
         where s.base_date = p_base_date
           and s.wh_cd = p_wh_cd
           and s.item_code = p_item_code;

        return query
        select true, true, null::text, coalesce(v_qty, 0), coalesce(v_ver, 0);
        return;
    end if;

    insert into public.inventory_snapshot(base_date, wh_cd, item_code, item_name, qty, version)
    values (p_base_date, p_wh_cd, p_item_code, nullif(trim(coalesce(p_item_name, '')), ''), 0, 0)
    on conflict (base_date, wh_cd, item_code) do nothing;

    select s.qty
      into v_before_qty
      from public.inventory_snapshot s
     where s.base_date = p_base_date
       and s.wh_cd = p_wh_cd
       and s.item_code = p_item_code;

    if p_expected_version is null then
        update public.inventory_snapshot as s
           set qty = s.qty + p_delta_qty,
               item_name = coalesce(nullif(trim(coalesce(p_item_name, '')), ''), s.item_name),
               version = s.version + 1
         where s.base_date = p_base_date
           and s.wh_cd = p_wh_cd
           and s.item_code = p_item_code
         returning s.qty, s.version into v_qty, v_ver;
    else
        update public.inventory_snapshot as s
           set qty = s.qty + p_delta_qty,
               item_name = coalesce(nullif(trim(coalesce(p_item_name, '')), ''), s.item_name),
               version = s.version + 1
         where s.base_date = p_base_date
           and s.wh_cd = p_wh_cd
           and s.item_code = p_item_code
           and s.version = p_expected_version
         returning s.qty, s.version into v_qty, v_ver;

        if not found then
            raise exception using
                message = 'VERSION_CONFLICT:' || (
                    select row_to_json(x)::text
                      from (
                          select base_date, wh_cd, item_code, item_name, qty, version
                            from public.inventory_snapshot
                           where base_date = p_base_date
                             and wh_cd = p_wh_cd
                             and item_code = p_item_code
                      ) x
                );
        end if;
    end if;

    insert into public.manual_inventory_adjustment(
        request_id,
        base_date,
        wh_cd,
        item_code,
        delta_qty,
        worker,
        reason,
        note,
        client_id,
        created_at,
        adjustment_type,
        before_qty,
        after_qty,
        version_after
    )
    values (
        p_request_id,
        p_base_date,
        p_wh_cd,
        p_item_code,
        p_delta_qty,
        p_worker,
        p_reason,
        p_note,
        p_client_id,
        now(),
        p_adjustment_type,
        v_before_qty,
        v_qty,
        v_ver
    );

    return query
    select true, false, null::text, v_qty, v_ver;
end;
$$;

create or replace function public.pg_inventory_save_actual_stock(
    p_request_id text,
    p_base_date date,
    p_wh_cd text,
    p_item_code text,
    p_item_name text default null,
    p_actual_qty numeric,
    p_worker text,
    p_expected_version integer default null,
    p_note text default null,
    p_client_id text default null
)
returns table(
    ok boolean,
    duplicated boolean,
    snapshot_id text,
    qty numeric,
    version integer
)
language plpgsql
as $$
declare
    v_exists boolean;
    v_qty numeric;
    v_ver integer;
begin
    if p_request_id is null or length(trim(p_request_id)) = 0 then
        raise exception 'request_id is required';
    end if;

    if p_wh_cd is null or length(trim(p_wh_cd)) = 0 then
        raise exception 'wh_cd is required';
    end if;

    if p_item_code is null or length(trim(p_item_code)) = 0 then
        raise exception 'item_code is required';
    end if;

    if p_worker is null or length(trim(p_worker)) = 0 then
        raise exception 'worker is required';
    end if;

    if p_actual_qty < 0 then
        raise exception 'actual_qty must be >= 0';
    end if;

    select exists(
        select 1
          from public.actual_inventory_entry
         where request_id = p_request_id
    ) into v_exists;

    if v_exists then
        select s.qty, s.version
          into v_qty, v_ver
          from public.inventory_snapshot s
         where s.base_date = p_base_date
           and s.wh_cd = p_wh_cd
           and s.item_code = p_item_code;

        return query
        select true, true, null::text, coalesce(v_qty, 0), coalesce(v_ver, 0);
        return;
    end if;

    insert into public.inventory_snapshot(base_date, wh_cd, item_code, item_name, qty, version)
    values (p_base_date, p_wh_cd, p_item_code, nullif(trim(coalesce(p_item_name, '')), ''), 0, 0)
    on conflict (base_date, wh_cd, item_code) do nothing;

    if p_expected_version is null then
        update public.inventory_snapshot as s
           set qty = p_actual_qty,
               item_name = coalesce(nullif(trim(coalesce(p_item_name, '')), ''), s.item_name),
               version = s.version + 1
         where s.base_date = p_base_date
           and s.wh_cd = p_wh_cd
           and s.item_code = p_item_code
         returning s.qty, s.version into v_qty, v_ver;
    else
        update public.inventory_snapshot as s
           set qty = p_actual_qty,
               item_name = coalesce(nullif(trim(coalesce(p_item_name, '')), ''), s.item_name),
               version = s.version + 1
         where s.base_date = p_base_date
           and s.wh_cd = p_wh_cd
           and s.item_code = p_item_code
           and s.version = p_expected_version
         returning s.qty, s.version into v_qty, v_ver;

        if not found then
            raise exception using
                message = 'VERSION_CONFLICT:' || (
                    select row_to_json(x)::text
                      from (
                          select base_date, wh_cd, item_code, item_name, qty, version
                            from public.inventory_snapshot
                           where base_date = p_base_date
                             and wh_cd = p_wh_cd
                             and item_code = p_item_code
                      ) x
                );
        end if;
    end if;

    insert into public.actual_inventory_entry(
        request_id,
        base_date,
        wh_cd,
        item_code,
        actual_qty,
        worker,
        note,
        client_id,
        expected_snapshot_version,
        snapshot_version_after,
        created_at
    )
    values (
        p_request_id,
        p_base_date,
        p_wh_cd,
        p_item_code,
        p_actual_qty,
        p_worker,
        p_note,
        p_client_id,
        p_expected_version,
        v_ver,
        now()
    );

    return query
    select true, false, null::text, v_qty, v_ver;
end;
$$;

commit;