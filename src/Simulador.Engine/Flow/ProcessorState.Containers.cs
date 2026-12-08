namespace Simulador.Engine.Flow;

internal sealed partial class ProcessorState
{
    private readonly bool _pack, _unpack;

    private void Pack(Station place)
    {
        var items = place.Items;
        var contents = new FlowEntity[place.Count - 1];
        var box = default(FlowEntity);
        var next = 0;
        for (var index = 0; index < place.Count; index++)
        {
            var item = items[index];
            if (item.Type == _outputType) box = item;
            else
            {
                Run.Recording?.Leave(item.Id);
                contents[next++] = item;
            }
            items[index] = default;
        }
        box = box with { Contents = contents };
        items[0] = box with { PreferredDestination = PreselectOnEntry(box) };
        _content += 1 - place.Count;
        place.Head = 0;
        place.Count = 1;
        _partCounts!.CopyTo(_missing!, 0);
    }

    private void Unpack(Station place)
    {
        var box = place.Items[0];
        var contents = box.Contents!;
        var outputs = contents.Count + 1;
        if (place.Items.Length < outputs) place.Items = new FlowEntity[outputs];
        for (var index = 0; index < contents.Count; index++)
        {
            var item = contents[index];
            Run.Recording?.Enter(item, Id);
            place.Items[index] = item with { PreferredDestination = PreselectOnEntry(item) };
        }
        box = box with { Contents = null };
        place.Items[contents.Count] = box with { PreferredDestination = PreselectOnEntry(box) };
        _content += contents.Count;
        place.Head = 0;
        place.Count = outputs;
    }
}
